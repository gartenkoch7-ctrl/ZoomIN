using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using ZoomIN.Core.Diagnostics;
using ZoomIN.Core.Games;

namespace ZoomIN.App.Games;

/// <summary>
/// Looks at start whether each game's adaptation is installed and stores it, so the filter per
/// window leaves an adapted game alone from the first frame (ADR-0034, decision 3). Before, only
/// the settings page "Spiele" refreshed it: an adaptation installed or removed outside ZoomIN (by
/// hand, by a ZoomIN update, by Steam's "verify files") got ZoomIN's filter on top until the page
/// was opened, for example "Inverted (smart)" over Bloons TD 6. The folder is read in the
/// background; the result is stored on the UI thread, like the page does.
/// </summary>
public sealed class GameInstallCheck
{
    private readonly GameAdaptationSettings _settings;
    private readonly IGameLocator _locator;
    private readonly IGameModInstaller _installer;
    private readonly ILogger _log;

    public GameInstallCheck(GameAdaptationSettings settings, IGameLocator locator, IGameModInstaller installer, ILogger<GameInstallCheck> log)
    {
        _settings = settings;
        _locator = locator;
        _installer = installer;
        _log = log;
    }

    /// <summary>Starts the check; call on the UI thread.</summary>
    public void Start()
    {
        var dispatcher = DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("Start the game install check on the UI thread.");
        _ = Task.Run(() => Check(dispatcher));
    }

    private void Check(DispatcherQueue dispatcher)
    {
        foreach (var game in GameCatalog.All)
        {
            using var activity = Telemetry.Source.StartActivity("zoomin.games.check");
            activity?.SetTag("zoomin.game", game.Id);
            try
            {
                var installed = _installer.Status(game, _locator.FindFolder(game)) == GameModStatus.Installed;
                activity?.SetTag("zoomin.games.installed", installed);
                dispatcher.TryEnqueue(() => Store(game, installed));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // The page looks again when opened; until then the stored value stays.
                _log.InstallCheckFailed(game.Id, ex.GetType().Name);
            }
        }
    }

    private void Store(GameInfo game, bool installed)
    {
        // An install or removal running from the page decides itself when it ends.
        if (_installer.Pending(game) is not null || _settings.For(game).Installed == installed)
        {
            return;
        }

        _settings.Update(game, options => options with { Installed = installed });
        _log.InstallChecked(game.Id, installed);
    }
}
