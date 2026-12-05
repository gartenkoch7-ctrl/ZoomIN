using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Icons (<see cref="UiRole.Icon"/>: monkeys, upgrades, coins, lives) get a thin light outline.
/// Their own outline is dark, so on the tiles and buttons the mod makes nearly black they melted
/// into the background (seen 2026-12-05). Unity's <see cref="Outline"/> draws the sprite again in
/// one colour around it, so the light edge follows the icon's shape. Icons that already carry an
/// outline or shadow of the game are left alone.
/// </summary>
internal sealed class IconOutliner
{
    private static readonly Color s_colour = new(1f, 1f, 1f, 0.85f);
    private static readonly Vector2 s_distance = new(1.5f, -1.5f);

    private readonly Dictionary<IntPtr, Outline> _added = new();
    private readonly List<IntPtr> _dead = new();

    public int Count => _added.Count;

    public void Add(Image img)
    {
        if (_added.ContainsKey(img.Pointer) || img.GetComponent<Shadow>() != null)
        {
            return;
        }

        var outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = s_colour;
        outline.effectDistance = s_distance;
        outline.useGraphicAlpha = true;
        _added[img.Pointer] = outline;
    }

    /// <summary>The image shows something else now (the game swapped its sprite): outline off.</summary>
    public void Remove(Image img)
    {
        if (_added.Remove(img.Pointer, out var outline) && outline != null)
        {
            UnityEngine.Object.Destroy(outline);
        }
    }

    public void RemoveAll()
    {
        foreach (var outline in _added.Values)
        {
            if (outline != null)
            {
                UnityEngine.Object.Destroy(outline);
            }
        }

        _added.Clear();
    }

    public void Prune()
    {
        _dead.Clear();
        foreach (var pair in _added)
        {
            if (pair.Value == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _added.Remove(key);
        }
    }
}
