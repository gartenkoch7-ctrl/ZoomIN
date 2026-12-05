using System;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// The pixel work for <see cref="ButtonRecolour"/>: a button's own colour (light blue, green, red,
/// the wooden rings of the main menu) is the hue that fills the outer band of its shape.
/// Starting there, the area of that hue is filled and darkened; it stops at outlines and other colours.
/// White symbols and anything inside an outline keep their brightness, so the content stays clear on a
/// dark button (user wish 2026-12-05: "not just dark, the content must stay clean").
/// </summary>
internal static class ButtonPixels
{
    public const float Factor = 0.3f;

    // Hue in 0–1. About ±25° counts as the button colour; the last fifth of the window fades.
    private const float HueWindow = 0.07f;
    private const float MinSaturation = 0.3f;
    private const float MinValue = 0.25f;
    private const int Bins = 24;

    // The edge (share of the shorter side) measured inwards from the first and last opaque pixel
    // of every row and column.
    private const float Edge = 0.22f;

    // The hue must fill this share of the edge, or the image has no clear button colour.
    private const float MinShare = 0.4f;

    /// <summary>Darkens the button colour in place; false if there is none (then nothing changed).</summary>
    public static bool Darken(Color32[] pixels, int width, int height)
    {
        var edge = EdgePixels(pixels, width, height);
        if (!DominantHue(pixels, edge, out var hue))
        {
            return false;
        }

        // Flood fill from the edge through pixels of the button hue (4 neighbours).
        var weight = new float[pixels.Length];
        var stack = new int[pixels.Length];
        var count = 0;
        for (var i = 0; i < pixels.Length; i++)
        {
            if (edge[i] && Weight(pixels[i], hue, out var w))
            {
                weight[i] = w;
                stack[count++] = i;
            }
        }

        while (count > 0)
        {
            var i = stack[--count];
            var x = i % width;
            Visit(i - width, i >= width);
            Visit(i + width, i < pixels.Length - width);
            Visit(i - 1, x > 0);
            Visit(i + 1, x < width - 1);
        }

        for (var i = 0; i < pixels.Length; i++)
        {
            if (weight[i] > 0)
            {
                var p = pixels[i];
                var scale = Mathf.Lerp(1f, Factor, weight[i]);
                pixels[i] = new Color32((byte)(p.r * scale), (byte)(p.g * scale), (byte)(p.b * scale), p.a);
            }
        }

        return true;

        void Visit(int n, bool inside)
        {
            if (inside && weight[n] == 0 && Weight(pixels[n], hue, out var w))
            {
                weight[n] = w;
                stack[count++] = n;
            }
        }
    }

    /// <summary>A clear colour (not grey or white), as a tint on an image.</summary>
    public static bool IsTint(Color c)
    {
        Color.RGBToHSV(c, out _, out var s, out _);
        return s >= MinSaturation;
    }

    // How much a pixel belongs to the button colour: 0 = not, 1 = fully; soft at the window edge.
    private static bool Weight(Color32 p, float hue, out float weight)
    {
        weight = 0;
        if (p.a == 0)
        {
            return false;
        }

        Color.RGBToHSV(p, out var h, out var s, out var v);
        var distance = HueDistance(h, hue);
        if (s < MinSaturation || v < MinValue || distance >= HueWindow)
        {
            return false;
        }

        weight = Math.Max(0.01f, Mathf.Clamp01((HueWindow - distance) / (HueWindow * 0.2f)));
        return true;
    }

    // Opaque pixels within the edge depth of the first and last opaque pixel of each row and column.
    private static bool[] EdgePixels(Color32[] pixels, int width, int height)
    {
        var edge = new bool[pixels.Length];
        var depth = Math.Max(2, (int)(Math.Min(width, height) * Edge));
        for (var y = 0; y < height; y++)
        {
            Mark(y * width, 1, width);
            Mark((y * width) + width - 1, -1, width);
        }

        for (var x = 0; x < width; x++)
        {
            Mark(x, width, height);
            Mark(x + ((height - 1) * width), -width, height);
        }

        return edge;

        void Mark(int start, int step, int length)
        {
            var found = 0;
            for (var k = 0; k < length && found < depth; k++)
            {
                var i = start + (k * step);
                if (pixels[i].a >= 128)
                {
                    edge[i] = true;
                    found++;
                }
                else if (found > 0)
                {
                    break;
                }
            }
        }
    }

    private static bool DominantHue(Color32[] pixels, bool[] edge, out float hue)
    {
        var bins = new int[Bins];
        var opaque = 0;
        for (var i = 0; i < pixels.Length; i++)
        {
            if (!edge[i])
            {
                continue;
            }

            opaque++;
            Color.RGBToHSV(pixels[i], out var h, out var s, out var v);
            if (s >= MinSaturation && v >= MinValue)
            {
                bins[Math.Min(Bins - 1, (int)(h * Bins))]++;
            }
        }

        // A gradient spreads the colour over neighbouring bins: count each bin with its neighbours.
        var best = 0;
        var bestSum = 0;
        for (var b = 0; b < Bins; b++)
        {
            var sum = bins[(b + Bins - 1) % Bins] + bins[b] + bins[(b + 1) % Bins];
            if (sum > bestSum)
            {
                best = b;
                bestSum = sum;
            }
        }

        hue = (best + 0.5f) / Bins;
        return opaque > 0 && bestSum >= opaque * MinShare;
    }

    private static float HueDistance(float a, float b)
    {
        var d = Math.Abs(a - b);
        return Math.Min(d, 1f - d);
    }
}
