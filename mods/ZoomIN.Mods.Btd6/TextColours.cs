using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Which texts become pure white on the darkened menus. Seen in the game (2026-12-05): grey
/// (0.5, 0.926), dark and dull brown texts read poorly on dark boards, and the former light grey of
/// the mod (0.92/0.94/0.97) did not look clean either. Strong colours carry meaning (green and red
/// prices, gold costs, yellow ribbons) and stay.
/// </summary>
internal static class TextColours
{
    // Below this saturation a colour counts as grey or dull (brown 0.808/0.608/0.337 has 0.58;
    // the green, gold and red of the game have 0.7 and more).
    private const float MinSignalSaturation = 0.65f;

    // A colour this dark is no signal on a dark board, whatever its hue.
    private const float MinSignalBrightness = 0.5f;

    public static Color White(Color c) => new(1f, 1f, 1f, c.a);

    /// <summary>True for a text colour that should be pure white instead.</summary>
    public static bool ShouldBeWhite(Color c)
    {
        var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        var min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        if (min >= 0.999f)
        {
            return false;
        }

        var saturation = max <= 0f ? 0f : (max - min) / max;
        return max < MinSignalBrightness || saturation < MinSignalSaturation;
    }
}
