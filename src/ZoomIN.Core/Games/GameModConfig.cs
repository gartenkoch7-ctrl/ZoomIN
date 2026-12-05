namespace ZoomIN.Core.Games;

/// <summary>
/// &lt;game&gt;\UserData\ZoomIN\btd6.json, the live settings the mod polls about once a second. The
/// property names are the contract with the mod (mods/ZoomIN.Mods.Btd6); do not rename them.
/// </summary>
public sealed record GameModConfig
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    public bool Enabled { get; set; } = true;

    public double MapDarkness { get; set; } = GameAdaptationOptions.DefaultMapDarkness;

    /// <summary>Menus dark with light text; always on for now.</summary>
    public bool Panels { get; set; } = true;

    /// <summary>Light outline on bloons; always on for now.</summary>
    public bool Outline { get; set; } = true;

    /// <summary>Light band along the bloon track; always on for now.</summary>
    public bool Track { get; set; } = true;

    /// <summary>Pointer size in the game, 1–4; 1 leaves the game's own pointer. Older mods ignore it.</summary>
    public double CursorScale { get; set; } = GameAdaptationOptions.DefaultCursorScale;

    public static GameModConfig From(GameAdaptationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var normalized = options.Normalized();
        return new() { Enabled = normalized.Enabled, MapDarkness = normalized.MapDarkness, CursorScale = normalized.CursorScale };
    }
}
