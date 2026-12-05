using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Menus and popups: panel backgrounds (the light blue and brown boards) get darker with their hue
/// kept, dark texts on them turn light; buttons and icons stay original, so they still stand out.
/// Popups appear at any time, so the UI is looked at a few times a second; each graphic is
/// changed once and changed again only if the game sets a new colour.
/// </summary>
internal sealed class PanelDarkener
{
    // Two full UI searches; about six times a second at 60 fps keeps a new popup from flashing
    // light for long without searching every frame.
    private const int ScanFrames = 10;
    private const int PruneScans = 30;
    private const float PanelFactor = 0.38f;
    private const float DarkTextLuma = 0.45f;

    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, Entry> _changed = new();
    private readonly Dictionary<IntPtr, bool> _panelSprites = new();
    private readonly List<IntPtr> _dead = new();
    private bool _on;
    private int _frames;
    private int _scans;

    public PanelDarkener(MelonLogger.Instance log) => _log = log;

    public void Update(ModConfig config)
    {
        var wanted = config.Enabled && config.Panels;
        if (wanted != _on)
        {
            _on = wanted;
            if (!wanted)
            {
                Restore();
                return;
            }
        }

        if (!_on || ++_frames % ScanFrames != 0)
        {
            return;
        }

        foreach (var img in UnityEngine.Object.FindObjectsOfType<Image>())
        {
            if (IsPanel(img.sprite))
            {
                Apply(img, Darker(img.color));
            }
        }

        foreach (var text in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            var c = text.color;
            if (Luma(c) < DarkTextLuma)
            {
                Apply(text, new Color(0.92f, 0.94f, 0.97f, c.a));
            }
        }

        if (++_scans % PruneScans == 0)
        {
            Prune();
        }
    }

    public void Restore()
    {
        foreach (var entry in _changed.Values)
        {
            if (entry.Graphic != null && entry.Graphic.color == entry.Applied)
            {
                entry.Graphic.color = entry.Original;
            }
        }

        _log.Msg($"Panels restored: {_changed.Count}");
        _changed.Clear();
    }

    private void Apply(Graphic graphic, Color applied)
    {
        var current = graphic.color;
        if (_changed.TryGetValue(graphic.Pointer, out var entry))
        {
            if (current == entry.Applied)
            {
                return;
            }

            // The game set a colour of its own (hover, state change): that is the new original.
            applied = graphic is Image ? Darker(current) : applied;
        }

        _changed[graphic.Pointer] = new Entry(graphic, current, applied);
        graphic.color = applied;
    }

    private bool IsPanel(Sprite sprite)
    {
        if (sprite == null)
        {
            return false;
        }

        if (!_panelSprites.TryGetValue(sprite.Pointer, out var panel))
        {
            panel = PanelNames.IsPanel(sprite.name);
            _panelSprites[sprite.Pointer] = panel;
        }

        return panel;
    }

    private void Prune()
    {
        // The verdict cache is keyed by native pointers; once a sprite is unloaded (scene change)
        // its address may be reused by another sprite, e.g. a button. Rebuilding it now and then
        // costs one name lookup per sprite.
        _panelSprites.Clear();
        _dead.Clear();
        foreach (var pair in _changed)
        {
            if (pair.Value.Graphic == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _changed.Remove(key);
        }
    }

    private static Color Darker(Color c) => new(c.r * PanelFactor, c.g * PanelFactor, c.b * PanelFactor, c.a);

    private static float Luma(Color c) => (0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b);

    private readonly record struct Entry(Graphic Graphic, Color Original, Color Applied);
}
