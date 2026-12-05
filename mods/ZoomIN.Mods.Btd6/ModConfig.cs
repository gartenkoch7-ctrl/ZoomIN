using System;
using System.IO;
using System.Text.Json;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// What ZoomIN wants, read from UserData\ZoomIN\btd6.json (written by ZoomIN, ADR-0034). Missing or
/// broken file: the adaptation is on with the default values, so a fresh install works at once.
/// </summary>
internal sealed record ModConfig
{
    public int Version { get; init; } = 1;

    public bool Enabled { get; init; } = true;

    /// <summary>Brightness factor for the map, 0.15–1 (1 = original).</summary>
    public float MapDarkness { get; init; } = 0.42f;

    /// <summary>Pointer size, 1–4 (1 = the game's own pointer); missing in configs of older ZoomIN versions.</summary>
    public float CursorScale { get; init; } = 1f;

    public float CursorFactor => float.IsFinite(CursorScale) ? Math.Clamp(CursorScale, 1f, 4f) : 1f;

    public bool Panels { get; init; } = true;

    public bool Outline { get; init; } = true;

    /// <summary>Light band along the bloon track.</summary>
    public bool Track { get; init; } = true;

    public float MapFactor => Math.Clamp(MapDarkness, 0.15f, 1f);

    public static ModConfig Read(string file)
    {
        try
        {
            return File.Exists(file)
                ? JsonSerializer.Deserialize<ModConfig>(File.ReadAllText(file)) ?? new ModConfig()
                : new ModConfig();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // ZoomIN may be writing it right now; the next poll reads it again.
            return null;
        }
    }
}
