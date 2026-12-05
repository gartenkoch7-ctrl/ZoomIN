namespace ZoomIN.Core.Games;

/// <summary>
/// Settings of one game's adaptation (ADR-0034). Properties use <c>set</c> for the JSON source
/// generator (see the remark on AppSettings); treat instances as immutable.
/// </summary>
public sealed record GameAdaptationOptions
{
    /// <summary>Spike value: the map keeps 42 % of its brightness.</summary>
    public const double DefaultMapDarkness = 0.42;

    /// <summary>Darker than this the map is hard to read; the mod clamps the same way.</summary>
    public const double MinMapDarkness = 0.15;

    public const double MaxMapDarkness = 1.0;

    public static GameAdaptationOptions Default { get; } = new();

    /// <summary>On from the factory: once installed, the adaptation acts (decision 4 of ADR-0034).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Despite its name (the JSON name is the contract with the mod) a brightness factor for the map:
    /// 1 = original, smaller = darker, <see cref="MinMapDarkness"/>–1.
    /// </summary>
    public double MapDarkness { get; set; } = DefaultMapDarkness;

    /// <summary>
    /// The adaptation is installed in the game folder, as last seen by the settings page or set by
    /// install/uninstall. Lets the filter per window decide without touching the disk (ADR-0034, decision 3).
    /// </summary>
    public bool Installed { get; set; }

    /// <summary>The adaptation acts in the game: installed and switched on.</summary>
    public bool IsActive => Installed && Enabled;

    /// <summary>A factor set by hand outside <see cref="MinMapDarkness"/>–1 (or not a number) is put back into range.</summary>
    public GameAdaptationOptions Normalized() => this with
    {
        MapDarkness = double.IsFinite(MapDarkness) ? Math.Clamp(MapDarkness, MinMapDarkness, MaxMapDarkness) : DefaultMapDarkness,
    };
}
