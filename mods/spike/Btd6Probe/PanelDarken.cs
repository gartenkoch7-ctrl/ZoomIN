using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike: darkens panel backgrounds (by sprite name, hue kept) and lightens dark texts on them.
/// Buttons and icons keep their colours. Toggle.
/// </summary>
internal sealed class PanelDarken
{
    private static readonly string[] s_panel = { "Panel", "Insert", "BG", "Frame", "SmallSquareWhite", "Window", "Container" };
    private static readonly string[] s_keep = { "Btn", "Button", "Icon", "Pip", "Glow", "Ray", "Star", "Medal", "Tower" };

    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, (Graphic Graphic, Color Old)> _changed = new();

    public PanelDarken(MelonLogger.Instance log) => _log = log;

    public float Factor { get; set; } = 0.38f;

    public void Toggle()
    {
        if (_changed.Count > 0)
        {
            foreach (var entry in _changed.Values)
            {
                if (entry.Graphic != null)
                {
                    entry.Graphic.color = entry.Old;
                }
            }

            _log.Msg($"Panels restored ({_changed.Count})");
            _changed.Clear();
            return;
        }

        var panels = 0;
        foreach (var img in UnityEngine.Object.FindObjectsOfType<Image>())
        {
            var name = img.sprite != null ? img.sprite.name : "";
            if (IsPanel(name))
            {
                var c = img.color;
                _changed[img.Pointer] = (img, c);
                img.color = new Color(c.r * Factor, c.g * Factor, c.b * Factor, c.a);
                panels++;
            }
        }

        var texts = 0;
        foreach (var t in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            var c = t.color;
            if (Luma(c) < 0.45f)
            {
                _changed[t.Pointer] = (t, c);
                t.color = new Color(0.92f, 0.94f, 0.97f, c.a);
                texts++;
            }
        }

        _log.Msg($"Panels darkened ({panels} panels, {texts} texts)");
    }

    private static bool IsPanel(string name)
    {
        if (name.Length == 0)
        {
            return false;
        }

        foreach (var keep in s_keep)
        {
            if (name.Contains(keep, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        foreach (var panel in s_panel)
        {
            if (name.Contains(panel, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static float Luma(Color c) => (0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b);
}
