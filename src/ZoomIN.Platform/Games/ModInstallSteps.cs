using System.Text.Json;
using Microsoft.Extensions.Logging;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// The file part of installing and removing (ADR-0034), run off the UI thread by
/// <see cref="GameModInstaller"/>. A failed install leaves the folder as it was: what it wrote is
/// removed again (<see cref="ModRemovalPlan.ForRollback"/>), an earlier install stays intact.
/// </summary>
internal sealed class ModInstallSteps
{
    private readonly ILogger _log;

    public ModInstallSteps(ILogger log)
    {
        _log = log;
    }
    public ModInstallResult WriteFiles(GameInfo game, ModFileOperations files, string modSource, string? zip)
    {
        ModInstallManifest? previous;
        IReadOnlyList<string> preexisting;
        try
        {
            // An unreadable manifest still marks an earlier install: its folder must survive a rollback.
            previous = files.HasManifest() ? ReadManifestOrNull(game, files) ?? new ModInstallManifest() : null;

            // What of MelonLoader's data was there before our loader; it is never removed. A loader we
            // installed earlier keeps its record (it created these folders itself).
            preexisting = previous is { LoaderInstalledByZoomIN: true } ? previous.PreexistingPaths ?? []
                : zip is null ? []
                : files.Existing([.. ModFolderLayout.LoaderDataFolders, .. ModFolderLayout.LoaderGeneratedFiles]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.InstallFailed(game.Id, ex.GetType().Name, 0);
            return Failure(ex);
        }

        var written = new List<string>();
        var attempted = new ModInstallManifest { LoaderInstalledByZoomIN = zip is not null, PreexistingPaths = preexisting };
        try
        {
            if (zip is not null && files.ExtractLoader(zip, written) is > 0 and var skipped)
            {
                _log.EntriesSkipped(game.Id, skipped);
            }

            files.CopyMod(modSource, game, written);

            // Installing again (e.g. a newer mod): a loader we put there earlier stays ours.
            var final = previous is null
                ? attempted with { Files = written }
                : attempted with
                {
                    LoaderInstalledByZoomIN = attempted.LoaderInstalledByZoomIN || previous.LoaderInstalledByZoomIN,
                    Files = (previous.Files ?? []).Concat(written).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                };
            files.WriteManifest(final);
            _log.Installed(game.Id, final.LoaderInstalledByZoomIN, written.Count);
            return ModInstallResult.Ok;
        }
        catch (Exception ex)
        {
            // Whatever went wrong: leave the folder as it was (the loader only goes if it is ours and new).
            var removed = TryRemove(files, ModRemovalPlan.ForRollback(attempted with { Files = written }, previous, game));
            _log.InstallFailed(game.Id, ex.GetType().Name, removed);
            return Failure(ex);
        }
    }

    public ModInstallResult Uninstall(GameInfo game, ModFileOperations files)
    {
        try
        {
            // An unreadable manifest must not block removal; without it only what is surely ours goes.
            var manifest = ReadManifestOrNull(game, files) ?? new ModInstallManifest { Files = [ModFolderLayout.ModFile(game)] };
            var removed = files.Remove(ModRemovalPlan.For(manifest));
            _log.Removed(game.Id, manifest.LoaderInstalledByZoomIN, removed);
            return ModInstallResult.Ok;
        }
        catch (Exception ex)
        {
            _log.RemovalFailed(game.Id, ex.GetType().Name);
            return Failure(ex);
        }
    }

    private static ModInstallResult Failure(Exception ex) =>
        ex is UnauthorizedAccessException ? ModInstallResult.AccessDenied : ModInstallResult.Failed;

    private ModInstallManifest? ReadManifestOrNull(GameInfo game, ModFileOperations files)
    {
        try
        {
            return files.ReadManifest();
        }
        catch (JsonException ex)
        {
            _log.ManifestUnreadable(game.Id, ex.GetType().Name);
            return null;
        }
    }

    private static int TryRemove(ModFileOperations files, ModRemovalPlan plan)
    {
        try
        {
            return files.Remove(plan);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
