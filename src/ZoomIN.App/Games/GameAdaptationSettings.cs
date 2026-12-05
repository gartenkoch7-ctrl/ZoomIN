using ZoomIN.App.Settings;
using ZoomIN.Core.Games;

namespace ZoomIN.App.Games;

/// <summary>
/// The game adaptations in the settings (M20): changes are saved and handed to the filter per
/// window at once, so a game whose adaptation is installed and on gets no ZoomIN filter on top
/// (ADR-0034, decision 3) and any other game gets it again.
/// </summary>
public sealed class GameAdaptationSettings
{
    private readonly SettingsService _settings;

    public GameAdaptationSettings(SettingsService settings)
    {
        _settings = settings;
    }

    public GameAdaptationOptions For(GameInfo game) => Games.For(game);

    /// <summary>Saves the change (nothing if it changes nothing) and updates the filter per window.</summary>
    public void Update(GameInfo game, Func<GameAdaptationOptions, GameAdaptationOptions> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var current = For(game);
        if (change(current) == current)
        {
            return;
        }

        _settings.Update(s =>
        {
            var games = s.Games ?? GameOptions.Default;
            return s with { Games = games.With(game, change(games.For(game))) };
        });

        var adapted = Games.AdaptedProcesses();
        _settings.Models.Windows.UpdateOptions(o => o.AdaptedGames.SetEquals(adapted) ? o : o with { AdaptedGames = adapted });
    }

    private GameOptions Games => _settings.Current.Games ?? GameOptions.Default;
}
