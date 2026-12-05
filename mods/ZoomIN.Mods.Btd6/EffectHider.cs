using System;
using System.Collections.Generic;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Decoration of the upgrade view (rays, patterns, glittering stars, <see cref="UiRole.Hide"/>):
/// switched off rather than made transparent, because the game animates the colour of some of
/// them, which would undo a colour every frame.
/// </summary>
internal sealed class EffectHider
{
    private readonly Dictionary<IntPtr, Image> _hidden = new();
    private readonly List<IntPtr> _dead = new();

    public int Count => _hidden.Count;

    public void Hide(Image img)
    {
        if (img.enabled)
        {
            img.enabled = false;
            _hidden[img.Pointer] = img;
        }
    }

    /// <summary>The image shows something else now (the game swapped its sprite): on again.</summary>
    public void Show(Image img)
    {
        if (_hidden.Remove(img.Pointer))
        {
            img.enabled = true;
        }
    }

    public void ShowAll()
    {
        foreach (var img in _hidden.Values)
        {
            if (img != null)
            {
                img.enabled = true;
            }
        }

        _hidden.Clear();
    }

    public void Prune()
    {
        _dead.Clear();
        foreach (var pair in _hidden)
        {
            if (pair.Value == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _hidden.Remove(key);
        }
    }
}
