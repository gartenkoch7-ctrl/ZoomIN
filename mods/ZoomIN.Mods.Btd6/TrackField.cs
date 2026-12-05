using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Paints the track band as one picture of the ground: every texel takes its colour from its
/// distance to the nearest path. So the band is the union of all paths: where paths cross, at any
/// angle, the edges end exactly at the other band and the fill is there once. Drawn as lines
/// instead, edges ran across crossings and the fill lay there twice; cutting the lines at the
/// crossings left crooked ends and unfilled wedges where paths cross at a shallow angle (seen
/// 2026-12-05). Points are in simulation units (x, y on the ground, z height). Runs once per map.
/// </summary>
internal static class TrackField
{
    /// <summary>Simulation units per texel; coarser on big maps to stay within <see cref="MaxSize"/>.</summary>
    public const float Texel = 0.25f;

    public const int MaxSize = 4096;

    /// <summary>The ground the band covers: all points plus the half width, in simulation units.</summary>
    public static Rect Bounds(List<Vector3[]> paths, float halfWidth)
    {
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        foreach (var path in paths)
        {
            foreach (var p in path)
            {
                xMin = Math.Min(xMin, p.x);
                yMin = Math.Min(yMin, p.y);
                xMax = Math.Max(xMax, p.x);
                yMax = Math.Max(yMax, p.y);
            }
        }

        var margin = halfWidth + 1f;
        return Rect.MinMaxRect(xMin - margin, yMin - margin, xMax + margin, yMax + margin);
    }

    /// <summary>Texel size that keeps both sides of <paramref name="bounds"/> within <see cref="MaxSize"/>.</summary>
    public static float TexelFor(Rect bounds) => Math.Max(Texel, Math.Max(bounds.width, bounds.height) / MaxSize);

    /// <summary>
    /// Distance from each texel centre to the nearest path, row by row from <paramref name="bounds"/>'s
    /// minimum (texel row 0 at y min). Only texels within <paramref name="reach"/> of a path get a
    /// real distance; the rest keep <see cref="float.MaxValue"/>.
    /// </summary>
    public static float[] Distances(List<Vector3[]> paths, Rect bounds, float texel, int width, int height, float reach)
    {
        var distances = new float[width * height];
        Array.Fill(distances, float.MaxValue);
        foreach (var path in paths)
        {
            for (var k = 0; k + 1 < path.Length; k++)
            {
                Stamp(distances, path[k], path[k + 1], bounds, texel, width, height, reach);
            }
        }

        for (var i = 0; i < distances.Length; i++)
        {
            if (distances[i] < float.MaxValue)
            {
                distances[i] = Mathf.Sqrt(distances[i]);
            }
        }

        return distances;
    }

    // Keeps squared distances while stamping; the caller takes the roots once at the end.
    private static void Stamp(float[] distances, Vector3 a, Vector3 b, Rect bounds, float texel, int width, int height, float reach)
    {
        var x0 = Math.Max(0, (int)((Math.Min(a.x, b.x) - reach - bounds.xMin) / texel));
        var x1 = Math.Min(width - 1, (int)((Math.Max(a.x, b.x) + reach - bounds.xMin) / texel));
        var y0 = Math.Max(0, (int)((Math.Min(a.y, b.y) - reach - bounds.yMin) / texel));
        var y1 = Math.Min(height - 1, (int)((Math.Max(a.y, b.y) + reach - bounds.yMin) / texel));
        var limit = reach * reach;
        for (var y = y0; y <= y1; y++)
        {
            var py = bounds.yMin + ((y + 0.5f) * texel);
            for (var x = x0; x <= x1; x++)
            {
                var px = bounds.xMin + ((x + 0.5f) * texel);
                var d = DistanceSquared(px, py, a, b);
                var i = (y * width) + x;
                if (d < limit && d < distances[i])
                {
                    distances[i] = d;
                }
            }
        }
    }

    internal static float DistanceSquared(float px, float py, Vector3 a, Vector3 b)
    {
        var abx = b.x - a.x;
        var aby = b.y - a.y;
        var length = (abx * abx) + (aby * aby);
        var t = length <= 0f ? 0f : Mathf.Clamp01((((px - a.x) * abx) + ((py - a.y) * aby)) / length);
        var dx = px - (a.x + (t * abx));
        var dy = py - (a.y + (t * aby));
        return (dx * dx) + (dy * dy);
    }
}
