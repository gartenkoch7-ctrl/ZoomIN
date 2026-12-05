using System.Collections.Generic;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Splits the track band where paths cross (other paths, or a path crossing itself, like Monkey
/// Meadow): drawn whole, the bright edges of one part ran straight across the other part and the
/// faint fill lay there twice (seen 2026-12-05). Edges are left out wherever the centre line lies
/// inside another part of the band; the fill is left out where an earlier part already has it.
/// Points are in simulation units (x, y on the ground, z height). Runs once per map.
/// </summary>
internal static class TrackRuns
{
    /// <summary>Distance between samples along a path.</summary>
    public const float Step = 1.5f;

    // Two parts within about 35° of each other run alongside rather than cross.
    private const float ParallelCos = 0.82f;

    /// <summary>Splits <paramref name="paths"/> into the runs to draw as edge and as fill.</summary>
    public static void Split(List<Vector3[]> paths, float halfWidth, List<List<Vector3>> edges, List<List<Vector3>> fills)
    {
        // Parts of the same path closer than this along it are neighbours, not a crossing: a bend
        // brings the path near itself without crossing.
        var selfGap = 4f * halfWidth;
        var samples = new List<List<Vector3>>(paths.Count);
        var arcs = new List<float[]>(paths.Count);
        foreach (var path in paths)
        {
            var sampled = Resample(path);
            samples.Add(sampled);
            arcs.Add(ArcLengths(sampled));
        }

        for (var p = 0; p < samples.Count; p++)
        {
            Collect(samples, arcs, p, halfWidth, selfGap, earlierOnly: false, edges);
            Collect(samples, arcs, p, halfWidth, selfGap, earlierOnly: true, fills);
        }
    }

    private static void Collect(List<List<Vector3>> samples, List<float[]> arcs, int p, float halfWidth, float selfGap, bool earlierOnly, List<List<Vector3>> runs)
    {
        List<Vector3> run = null;
        var path = samples[p];
        for (var i = 0; i < path.Count; i++)
        {
            if (Covered(samples, arcs, p, i, halfWidth, selfGap, earlierOnly))
            {
                run = Close(run, runs);
                continue;
            }

            run ??= new List<Vector3>();
            run.Add(path[i]);
        }

        Close(run, runs);
    }

    private static List<Vector3> Close(List<Vector3> run, List<List<Vector3>> runs)
    {
        if (run is { Count: >= 2 })
        {
            runs.Add(run);
        }

        return null;
    }

    // Fill: covered by any earlier part. Edges: covered by any part crossing at an angle, but by
    // a part running alongside (two paths sharing one stretch of track) only if that part is
    // earlier, so a shared stretch keeps the edges of one of them.
    private static bool Covered(List<List<Vector3>> samples, List<float[]> arcs, int p, int i, float halfWidth, float selfGap, bool earlierOnly)
    {
        var path = samples[p];
        var point = path[i];
        var own = Direction(path[Mathf.Max(i - 1, 0)], path[Mathf.Min(i + 1, path.Count - 1)]);
        var limit = halfWidth * halfWidth;
        for (var q = 0; q < samples.Count; q++)
        {
            var other = samples[q];
            for (var j = 0; j + 1 < other.Count; j++)
            {
                if (q == p && Mathf.Abs(arcs[p][j] - arcs[p][i]) <= selfGap)
                {
                    continue;
                }

                if (DistanceSquared(point, other[j], other[j + 1]) >= limit)
                {
                    continue;
                }

                var earlier = q < p || (q == p && j < i);
                var alongside = Mathf.Abs(Vector2.Dot(own, Direction(other[j], other[j + 1]))) > ParallelCos;
                if (earlier || (!earlierOnly && !alongside))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Vector2 Direction(Vector3 a, Vector3 b)
    {
        var d = new Vector2(b.x - a.x, b.y - a.y);
        return d.sqrMagnitude > 0f ? d.normalized : Vector2.zero;
    }

    // On the ground only: a bridge over the track is still a crossing on screen.
    private static float DistanceSquared(Vector3 point, Vector3 a, Vector3 b)
    {
        var abx = b.x - a.x;
        var aby = b.y - a.y;
        var length = (abx * abx) + (aby * aby);
        var t = length <= 0f ? 0f : Mathf.Clamp01((((point.x - a.x) * abx) + ((point.y - a.y) * aby)) / length);
        var dx = point.x - (a.x + (t * abx));
        var dy = point.y - (a.y + (t * aby));
        return (dx * dx) + (dy * dy);
    }

    // Distance along the path up to each sample. Samples are not evenly spaced: every model point
    // stays one, and model points crowd in bends, so counting samples made a bend look like a far
    // part of the path lying across it and cut the edges there (seen 2026-12-05).
    private static float[] ArcLengths(List<Vector3> samples)
    {
        var arcs = new float[samples.Count];
        for (var i = 1; i < samples.Count; i++)
        {
            var a = samples[i - 1];
            var b = samples[i];
            arcs[i] = arcs[i - 1] + Mathf.Sqrt(((b.x - a.x) * (b.x - a.x)) + ((b.y - a.y) * (b.y - a.y)));
        }

        return arcs;
    }

    private static List<Vector3> Resample(Vector3[] path)
    {
        var result = new List<Vector3> { path[0] };
        for (var k = 0; k + 1 < path.Length; k++)
        {
            var a = path[k];
            var b = path[k + 1];
            var length = Mathf.Sqrt(((b.x - a.x) * (b.x - a.x)) + ((b.y - a.y) * (b.y - a.y)));

            // A repeated point (or one straight above, on a ramp) has no direction on the ground,
            // which would count as crossing every part near it.
            if (length <= 0.001f)
            {
                continue;
            }

            var steps = Mathf.Max(1, Mathf.CeilToInt(length / Step));
            for (var s = 1; s <= steps; s++)
            {
                result.Add(Vector3.Lerp(a, b, (float)s / steps));
            }
        }

        return result;
    }
}
