using System;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// The large pointer's picture: a classic arrow, white with a black rim, drawn from a signed distance
/// to its outline so it stays smooth at every size. Units: tip at (0, 0), x right, y down; at scale 1
/// one unit is about one screen pixel at 1080p.
/// </summary>
internal static class ArrowShape
{
    /// <summary>Unit square the texture covers, tip included with a small margin.</summary>
    public const float Extent = 22f;

    private const float Margin = 1f;
    private const float RimWidth = 1.4f;

    // Concave outline, clockwise on screen: tip, down the left edge, notch, tail, back up to the wing.
    private static readonly Vector2[] s_outline =
    {
        new(0f, 0f),
        new(0f, 17f),
        new(4.2f, 13.2f),
        new(7f, 19.6f),
        new(9.6f, 18.5f),
        new(6.8f, 12.2f),
        new(12.2f, 12.2f),
    };

    /// <summary>Where the tip sits in the texture, as a RectTransform pivot (origin bottom left).</summary>
    public static Vector2 Pivot => new(Margin / Extent, 1f - (Margin / Extent));

    /// <summary>Pixels of a square texture, row 0 at the bottom as Unity expects.</summary>
    public static Color32[] Pixels(int size)
    {
        var pixels = new Color32[size * size];
        var unitsPerPixel = Extent / size;
        for (var row = 0; row < size; row++)
        {
            var y = ((size - row - 0.5f) * unitsPerPixel) - Margin;
            for (var column = 0; column < size; column++)
            {
                var x = ((column + 0.5f) * unitsPerPixel) - Margin;
                pixels[(row * size) + column] = Shade(SignedDistance(x, y) / unitsPerPixel, RimWidth / unitsPerPixel);
            }
        }

        return pixels;
    }

    // fromEdge in pixels, positive inside: half a pixel of blending on the outer edge and between rim and fill.
    private static Color32 Shade(float fromEdge, float rim)
    {
        var alpha = Mathf.Clamp01(fromEdge + 0.5f);
        var white = (byte)(255f * Mathf.Clamp01(fromEdge - rim + 0.5f));
        return new Color32(white, white, white, (byte)(255f * alpha));
    }

    private static float SignedDistance(float x, float y)
    {
        var nearest = float.MaxValue;
        var inside = false;
        for (int i = 0, j = s_outline.Length - 1; i < s_outline.Length; j = i++)
        {
            var a = s_outline[j];
            var b = s_outline[i];
            nearest = Math.Min(nearest, DistanceToSegment(x, y, a, b));
            if ((a.y > y) != (b.y > y) && x < a.x + ((y - a.y) / (b.y - a.y) * (b.x - a.x)))
            {
                inside = !inside;
            }
        }

        return inside ? nearest : -nearest;
    }

    private static float DistanceToSegment(float x, float y, Vector2 a, Vector2 b)
    {
        var dx = b.x - a.x;
        var dy = b.y - a.y;
        var t = Mathf.Clamp01((((x - a.x) * dx) + ((y - a.y) * dy)) / ((dx * dx) + (dy * dy)));
        var px = a.x + (t * dx) - x;
        var py = a.y + (t * dy) - y;
        return MathF.Sqrt((px * px) + (py * py));
    }
}
