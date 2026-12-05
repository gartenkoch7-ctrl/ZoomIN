using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Darkens materials that have no main texture to copy, such as the water shader graphs (sea,
/// shore waves): their look comes from colour properties (light, medium, dark water colour), so
/// every colour property is scaled by the factor. Alpha stays, and so does the hue.
/// </summary>
internal sealed class ColourTint
{
    private readonly List<(Material Mat, int Id, Color Original)> _changed = new();
    private readonly HashSet<IntPtr> _done = new();

    public int Count => _done.Count;

    /// <summary>Scales the colour properties of <paramref name="mat"/>; false if it has none.</summary>
    public bool Apply(Material mat, float factor)
    {
        if (_done.Contains(mat.Pointer))
        {
            return true;
        }

        var shader = mat.shader;
        var any = false;
        var count = shader.GetPropertyCount();
        for (var i = 0; i < count; i++)
        {
            if (shader.GetPropertyType(i) != ShaderPropertyType.Color)
            {
                continue;
            }

            // By id: Unity calls taking a string fail through this game's interop.
            var id = shader.GetPropertyNameId(i);
            var original = mat.GetColor(id);
            _changed.Add((mat, id, original));
            mat.SetColor(id, new Color(original.r * factor, original.g * factor, original.b * factor, original.a));
            any = true;
        }

        if (any)
        {
            _done.Add(mat.Pointer);
        }

        return any;
    }

    /// <summary>Puts every original colour back on materials that still exist.</summary>
    public void Restore()
    {
        foreach (var (mat, id, original) in _changed)
        {
            if (mat != null)
            {
                mat.SetColor(id, original);
            }
        }

        _changed.Clear();
        _done.Clear();
    }
}
