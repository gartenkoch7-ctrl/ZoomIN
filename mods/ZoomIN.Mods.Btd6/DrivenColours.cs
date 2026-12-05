using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Graphics whose colour the game writes every frame (the upgrade tiles are animated, seen
/// 2026-12-05): a colour set on the graphic is gone a frame later. These are darkened through
/// their <see cref="CanvasRenderer"/> colour instead, which the animation leaves alone and which
/// multiplies with the graphic's colour. A button transition may set that colour too; then its
/// value becomes the new original.
/// </summary>
internal sealed class DrivenColours
{
    private readonly Dictionary<IntPtr, Entry> _driven = new();
    private readonly List<IntPtr> _dead = new();

    public int Count => _driven.Count;

    public bool Contains(Graphic graphic) => _driven.ContainsKey(graphic.Pointer);

    public void Take(Graphic graphic, float factor)
    {
        var original = graphic.canvasRenderer.GetColor();
        var applied = Scaled(original, factor);
        _driven[graphic.Pointer] = new Entry(graphic, original, applied, factor);
        graphic.canvasRenderer.SetColor(applied);
    }

    public void Refresh(Graphic graphic)
    {
        var entry = _driven[graphic.Pointer];
        var current = graphic.canvasRenderer.GetColor();
        if (current != entry.Applied)
        {
            Take(graphic, entry.Factor);
        }
    }

    public void Release(Graphic graphic)
    {
        if (_driven.Remove(graphic.Pointer, out var entry))
        {
            Undo(entry);
        }
    }

    public void RestoreAll()
    {
        foreach (var entry in _driven.Values)
        {
            if (entry.Graphic != null)
            {
                Undo(entry);
            }
        }

        _driven.Clear();
    }

    public void Prune()
    {
        _dead.Clear();
        foreach (var pair in _driven)
        {
            if (pair.Value.Graphic == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _driven.Remove(key);
        }
    }

    private static void Undo(Entry entry)
    {
        if (entry.Graphic.canvasRenderer.GetColor() == entry.Applied)
        {
            entry.Graphic.canvasRenderer.SetColor(entry.Original);
        }
    }

    private static Color Scaled(Color c, float factor) => new(c.r * factor, c.g * factor, c.b * factor, c.a);

    private readonly record struct Entry(Graphic Graphic, Color Original, Color Applied, float Factor);
}
