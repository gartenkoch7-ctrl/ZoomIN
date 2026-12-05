using Microsoft.Extensions.Logging;
using ZoomIN.App.Games;
using ZoomIN.App.Localization;
using ZoomIN.Core.Games;

namespace ZoomIN.App.ViewModels;

/// <summary>
/// Page "Spiele" (M20, ADR-0034): the games of <see cref="GameCatalog"/>, install, update and remove
/// their adaptation, switch it on and off live (the mod polls the config file the switch writes).
/// Runs on the UI thread; install and removal are awaited. The page builds a new view model on every
/// visit, so an operation still running from an earlier visit is picked up from the installer.
/// </summary>
public sealed class GamesViewModel
{
    private const string InstallOperation = "install";
    private const string UpdateOperation = "update";
    private const string UninstallOperation = "uninstall";
    private readonly GameAdaptationSettings _settings;
    private readonly IGameModInstaller _installer;
    private readonly IGameModConfigWriter _config;
    private readonly ILogger _log;

    public GamesViewModel(
        GameAdaptationSettings settings, IGameLocator locator, IGameModInstaller installer, IGameModConfigWriter config, ILogger<GamesViewModel> log)
    {
        _settings = settings;
        _installer = installer;
        _config = config;
        _log = log;
        Games = GameCatalog.All.Select(game =>
        {
            var folder = locator.FindFolder(game);
            return new GameRow(game, folder, installer.IsModAvailable(game), installer.Status(game, folder), settings.For(game), OnEnabledChanged, OnCursorScaleChanged);
        }).ToList();

        foreach (var row in Games)
        {
            if (installer.Pending(row.Game) is { } pending)
            {
                row.IsBusy = true;
                _ = FollowAsync(row, pending);
            }
            else
            {
                Refresh(row);
            }
        }
    }

    public IReadOnlyList<GameRow> Games { get; }

    /// <summary>After the user confirmed the warning dialog, or "Update" on an installed game.</summary>
    public async Task InstallAsync(GameRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Folder is not { } folder || row.IsBusy)
        {
            return;
        }

        var operation = row.IsInstalled ? UpdateOperation : InstallOperation;
        row.IsBusy = true;
        try
        {
            row.Message = Text.Get("Games.Busy.Install");
            var result = await _installer.InstallAsync(row.Game, folder, _settings.For(row.Game), CancellationToken.None);
            Done(row, operation, result);
        }
        finally
        {
            row.IsBusy = false;
        }
    }

    public async Task UninstallAsync(GameRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Folder is not { } folder || row.IsBusy)
        {
            return;
        }

        row.IsBusy = true;
        try
        {
            row.Message = Text.Get("Games.Busy.Uninstall");
            var result = await _installer.UninstallAsync(row.Game, folder);
            Done(row, UninstallOperation, result);
        }
        finally
        {
            row.IsBusy = false;
        }
    }

    public void Declined(GameRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        _log.InstallDeclined(row.Game.Id);
    }

    /// <summary>An unexpected error in a page action: logged, shown as "did not work".</summary>
    public void Failed(GameRow row, string operation, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(row);
        _log.ActionFailed(exception, row.Game.Id, operation);
        row.IsBusy = false;
        row.Message = Text.Get("Games.Result.Unexpected");
        Refresh(row);
    }

    private async Task FollowAsync(GameRow row, Task pending)
    {
        // Completes on the UI thread (captured context) and never fails (see IGameModInstaller.Pending).
        await pending;
        row.IsBusy = false;
        Refresh(row);
    }

    private void Done(GameRow row, string operation, ModInstallResult result)
    {
        Refresh(row);
        var key = (result is ModInstallResult.Failed or ModInstallResult.AccessDenied) && operation == UninstallOperation ? "Games.Result.Uninstall." + result
            : result != ModInstallResult.Ok ? "Games.Result." + result
            : operation == UninstallOperation ? "Games.Done.Uninstall"
            : operation == UpdateOperation ? "Games.Done.Update"
            : "Games.Done.Install";
        row.Message = Text.Format(key, row.Name);
        _log.Finished(row.Game.Id, operation, result);
    }

    // Status from the game folder; the settings remember whether it is installed, so the filter per
    // window can decide without looking into the folder.
    private void Refresh(GameRow row)
    {
        row.Status = _installer.Status(row.Game, row.Folder);
        row.UpdateAvailable = row.IsInstalled && row.Folder is { } folder && _installer.IsModOutdated(row.Game, folder);
        _settings.Update(row.Game, options => options with { Installed = row.IsInstalled });
    }

    // Saved in the settings and, if installed, written for the mod at once: it acts live.
    private void OnEnabledChanged(GameRow row, bool enabled)
    {
        _settings.Update(row.Game, options => options with { Enabled = enabled });
        _log.Switched(row.Game.Id, enabled);
        WriteLive(row);
    }

    private void OnCursorScaleChanged(GameRow row, double scale)
    {
        _settings.Update(row.Game, options => (options with { CursorScale = scale }).Normalized());
        var saved = _settings.For(row.Game).CursorScale;
        _log.CursorScaleChanged(row.Game.Id, saved);
        WriteLive(row);
    }

    private void WriteLive(GameRow row)
    {
        if (row.IsInstalled && row.Folder is { } folder)
        {
            // Saved anyway; the mod keeps the old state until a later write succeeds.
            row.Message = _config.Write(row.Game, folder, _settings.For(row.Game)) ? string.Empty : Text.Get("Games.Result.SwitchNotWritten");
        }
    }
}
