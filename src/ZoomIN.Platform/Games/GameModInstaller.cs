using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using ZoomIN.Core.Diagnostics;
using ZoomIN.Core.Folders;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// Installs and removes a game adaptation (ADR-0034): MelonLoader (pinned, SHA-256 checked) unless
/// a loader is already there, our mod from GameMods\ next to ZoomIN.exe, the install manifest and the
/// live config. Never overwrites a file of the game or of someone else's loader; removes exactly
/// what it wrote. Refuses while the game runs, and while another operation for the game runs.
/// </summary>
public sealed class GameModInstaller : IGameModInstaller
{
    private readonly ILogger _log;
    private readonly MelonLoaderDownloader _loader;
    private readonly IGameModConfigWriter _config;
    private readonly string _modFolder;
    private readonly Func<GameInfo, bool> _isRunning;
    private readonly ModInstallSteps _steps;
    private readonly GameOperationGate _gate = new();

    public GameModInstaller(ILogger<GameModInstaller> log, HttpClient http, IAppFolders folders, IGameModConfigWriter config)
        : this(log, new MelonLoaderDownloader(log, http, folders.GameDownloads()), config, Path.Combine(AppContext.BaseDirectory, "GameMods"), IsProcessRunning)
    {
    }

    /// <summary>For tests: own loader source, mod folder and running check.</summary>
    internal GameModInstaller(ILogger log, MelonLoaderDownloader loader, IGameModConfigWriter config, string modFolder, Func<GameInfo, bool> isRunning)
    {
        _log = log;
        _loader = loader;
        _config = config;
        _modFolder = modFolder;
        _isRunning = isRunning;
        _steps = new ModInstallSteps(log);
    }

    public bool IsModAvailable(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return File.Exists(ModSource(game));
    }

    public bool IsModOutdated(GameInfo game, string folder)
    {
        ArgumentNullException.ThrowIfNull(game);
        var source = ModSource(game);
        var target = Path.Combine(folder, ModFolderLayout.ModFile(game));
        try
        {
            return File.Exists(source) && new ModFileOperations(folder).HasManifest()
                && (!File.Exists(target) || !SameContent(source, target));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public GameModStatus Status(GameInfo game, string? folder) =>
        folder is null ? GameModStatus.GameNotFound
        : new ModFileOperations(folder).HasManifest() ? GameModStatus.Installed
        : GameModStatus.NotInstalled;

    public Task? Pending(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return _gate.Pending(game.Id);
    }

    public async Task<ModInstallResult> InstallAsync(GameInfo game, string folder, GameAdaptationOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(game);
        using var activity = Telemetry.Source.StartActivity("zoomin.games.install")?.SetTag("zoomin.game", game.Id);
        var result = await _gate.RunAsync(game.Id, () => InstallCoreAsync(game, folder, options, cancellationToken)).ConfigureAwait(false);
        Finish(activity, result);
        return result;
    }

    public async Task<ModInstallResult> UninstallAsync(GameInfo game, string folder)
    {
        ArgumentNullException.ThrowIfNull(game);
        using var activity = Telemetry.Source.StartActivity("zoomin.games.uninstall")?.SetTag("zoomin.game", game.Id);
        var result = await _gate.RunAsync(game.Id, async () =>
        {
            var refusal = Refusal(game, "uninstall", needsMod: false);
            return refusal != ModInstallResult.Ok
                ? refusal
                : await Task.Run(() => _steps.Uninstall(game, new ModFileOperations(folder))).ConfigureAwait(false);
        }).ConfigureAwait(false);
        Finish(activity, result);
        return result;
    }

    private async Task<ModInstallResult> InstallCoreAsync(GameInfo game, string folder, GameAdaptationOptions options, CancellationToken cancellationToken)
    {
        var refusal = Refusal(game, "install", needsMod: true);
        if (refusal != ModInstallResult.Ok)
        {
            return refusal;
        }

        var files = new ModFileOperations(folder);
        string? zip = null;
        if (files.HasLoader())
        {
            _log.LoaderPresent(game.Id);
        }
        else
        {
            (var download, zip) = await _loader.GetAsync(cancellationToken).ConfigureAwait(false);
            if (download != ModInstallResult.Ok)
            {
                return download;
            }
        }

        var result = await Task.Run(() => _steps.WriteFiles(game, files, ModSource(game), zip)).ConfigureAwait(false);
        return result == ModInstallResult.Ok && !_config.Write(game, folder, options) ? ModInstallResult.ConfigNotWritten : result;
    }

    // Whether the game runs could not be checked: refuse rather than write into files it may use.
    private ModInstallResult Refusal(GameInfo game, string operation, bool needsMod)
    {
        ModInstallResult result;
        try
        {
            result = _isRunning(game) ? ModInstallResult.GameRunning
                : needsMod && !IsModAvailable(game) ? ModInstallResult.ModFileMissing
                : ModInstallResult.Ok;
        }
        catch (Exception)
        {
            result = ModInstallResult.Failed;
        }

        if (result != ModInstallResult.Ok)
        {
            _log.Refused(game.Id, operation, result);
        }

        return result;
    }

    private string ModSource(GameInfo game) => Path.Combine(_modFolder, game.ModFileName);

    private static bool SameContent(string first, string second) =>
        new FileInfo(first).Length == new FileInfo(second).Length
        && SHA256.HashData(File.ReadAllBytes(first)).AsSpan().SequenceEqual(SHA256.HashData(File.ReadAllBytes(second)));

    private static void Finish(Activity? activity, ModInstallResult result)
    {
        activity?.SetTag("zoomin.games.result", result.ToString());
        if (result != ModInstallResult.Ok)
        {
            activity?.SetStatus(ActivityStatusCode.Error, result.ToString());
        }
    }

    private static bool IsProcessRunning(GameInfo game)
    {
        var processes = Process.GetProcessesByName(game.ProcessWithoutExtension);
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }
}
