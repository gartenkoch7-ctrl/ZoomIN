namespace ZoomIN.Core.Games;

/// <summary>
/// Game adaptations (M20), shared by all profiles: one entry per game of <see cref="GameCatalog"/>.
/// Properties use <c>set</c> for the JSON source generator (see the remark on AppSettings).
/// </summary>
public sealed record GameOptions
{
    public static GameOptions Default { get; } = new();

    public GameAdaptationOptions Btd6 { get; set; } = GameAdaptationOptions.Default;

    /// <summary>The options of <paramref name="game"/>, or the defaults for a game without its own entry.</summary>
    public GameAdaptationOptions For(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return (game.Id == GameCatalog.Btd6.Id ? Btd6 : null) ?? GameAdaptationOptions.Default;
    }

    /// <summary>Returns a copy with <paramref name="options"/> stored for <paramref name="game"/>.</summary>
    public GameOptions With(GameInfo game, GameAdaptationOptions options)
    {
        ArgumentNullException.ThrowIfNull(game);
        return game.Id == GameCatalog.Btd6.Id ? this with { Btd6 = options } : this;
    }

    /// <summary>
    /// Programs of the games whose adaptation is installed and on: ZoomIN's own colour filter stays off
    /// for them (ADR-0034, decision 3; see <see cref="WindowFilters.WindowFilterOptions.AdaptedGames"/>).
    /// </summary>
    public IReadOnlySet<string> AdaptedProcesses()
    {
        var processes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var game in GameCatalog.All)
        {
            if (For(game).IsActive)
            {
                processes.Add(game.Process);
            }
        }

        return processes;
    }

    /// <summary>A hand-edited file may hold null or out-of-range values.</summary>
    public GameOptions Normalized() => this with { Btd6 = (Btd6 ?? GameAdaptationOptions.Default).Normalized() };
}
