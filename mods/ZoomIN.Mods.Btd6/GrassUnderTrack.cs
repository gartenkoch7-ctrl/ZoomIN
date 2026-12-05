using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Puts the map's grass tufts that touch the track under the band: they are small 3D meshes that
/// stand higher than the band, so they were drawn over it (seen 2026-12-05). Each such tuft is
/// squashed flat onto its foot (and lowered if its foot is above the band), so the band lies over
/// it. The game's camera sees the blades from the side, so a flat tuft all but disappears; tufts
/// beside the band stay as they are. Undone when the map changes or the band goes. Runs once per
/// map.
/// </summary>
internal sealed class GrassUnderTrack
{
    // World units. Bigger "grass" renderers are ground, not tufts.
    private const float MaxTuftSize = 30f;

    private const float Flat = 0.02f;

    // Keeps the flattened tuft clearly below the band.
    private const float Gap = 0.1f;

    private readonly List<Changed> _changed = new();

    /// <summary>Flattens the tufts near <paramref name="paths"/>; returns how many.</summary>
    public int Lower(GameObject map, List<Vector3[]> paths, float halfWidth, float bandHeight)
    {
        var root = map.transform;
        foreach (var renderer in map.GetComponentsInChildren<Renderer>(true))
        {
            var bounds = renderer.bounds;
            if (bounds.max.y < bandHeight || bounds.size.x > MaxTuftSize || bounds.size.z > MaxTuftSize
                || !IsGrass(renderer.transform, root))
            {
                continue;
            }

            // World (x, height, z) is simulation (x, -z) on the ground.
            var reach = halfWidth + Math.Max(bounds.extents.x, bounds.extents.z);
            if (!Near(paths, bounds.center.x, -bounds.center.z, reach))
            {
                continue;
            }

            var tuft = TuftRoot(renderer.transform, root);
            if (Contains(tuft))
            {
                continue;
            }

            _changed.Add(new Changed(tuft, tuft.localScale, tuft.position));
            var foot = tuft.position.y;
            var scale = tuft.localScale;
            tuft.localScale = new Vector3(scale.x, scale.y * Flat, scale.z);

            // Skinned bounds only update on the next frame, so the new top is worked out here.
            var top = foot + ((bounds.max.y - foot) * Flat);
            if (top >= bandHeight - Gap)
            {
                tuft.position -= new Vector3(0f, top - bandHeight + Gap, 0f);
            }
        }

        return _changed.Count;
    }

    /// <summary>Gives the tufts their shape back, where they still exist.</summary>
    public void Restore()
    {
        foreach (var changed in _changed)
        {
            if (changed.Tuft != null)
            {
                changed.Tuft.localScale = changed.Scale;
                changed.Tuft.position = changed.Position;
            }
        }

        _changed.Clear();
    }

    private bool Contains(Transform tuft)
    {
        foreach (var changed in _changed)
        {
            if (changed.Tuft == tuft)
            {
                return true;
            }
        }

        return false;
    }

    // Grass by name of the object or one of its parents, as the maps name them ("Grass", "GrassBright").
    private static bool IsGrass(Transform transform, Transform root)
    {
        for (var t = transform; t != null && t != root; t = t.parent)
        {
            if (t.name.Contains("grass", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // The highest parent that holds only this tuft: the placed tuft, above the parts its wave
    // animation moves, below the group holding all tufts.
    private static Transform TuftRoot(Transform transform, Transform root)
    {
        var tuft = transform;
        while (tuft.parent != null && tuft.parent != root && tuft.parent.GetComponentsInChildren<Renderer>(true).Length == 1)
        {
            tuft = tuft.parent;
        }

        return tuft;
    }

    private static bool Near(List<Vector3[]> paths, float x, float y, float reach)
    {
        var limit = reach * reach;
        foreach (var path in paths)
        {
            for (var k = 0; k + 1 < path.Length; k++)
            {
                if (TrackField.DistanceSquared(x, y, path[k], path[k + 1]) < limit)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private readonly record struct Changed(Transform Tuft, Vector3 Scale, Vector3 Position);
}
