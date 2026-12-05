using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Rough first tries: darken everything whose path names the map (F9), darken light UI images and
/// lighten their texts (F10). Each toggle restores the colours it changed.
/// </summary>
internal sealed class Experiments
{
    private const float MapFactor = 0.45f;
    private const float PanelLuma = 0.6f;

    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, (Material Mat, string Prop, Color Old)> _map = new();
    private readonly Dictionary<IntPtr, (Graphic Graphic, Color Old)> _ui = new();

    public Experiments(MelonLogger.Instance log) => _log = log;

    public void Forget()
    {
        _map.Clear();
        _ui.Clear();
    }

    public void ToggleMap()
    {
        if (_map.Count > 0)
        {
            foreach (var entry in _map.Values)
            {
                if (entry.Mat != null)
                {
                    entry.Mat.SetColor(entry.Prop, entry.Old);
                }
            }

            _log.Msg($"Map restored ({_map.Count} materials)");
            _map.Clear();
            return;
        }

        foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            var path = SceneDump.PathOf(r.transform);
            if (!path.Contains("Map", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var mat in r.materials)
            {
                var prop = mat.HasProperty("_BaseColor") ? "_BaseColor" : mat.HasProperty("_Color") ? "_Color" : null;
                if (prop == null || _map.ContainsKey(mat.Pointer))
                {
                    continue;
                }

                var old = mat.GetColor(prop);
                _map[mat.Pointer] = (mat, prop, old);
                mat.SetColor(prop, new Color(old.r * MapFactor, old.g * MapFactor, old.b * MapFactor, old.a));
            }
        }

        _log.Msg($"Map darkened ({_map.Count} materials)");
    }

    public void ToggleMenus()
    {
        if (_ui.Count > 0)
        {
            foreach (var entry in _ui.Values)
            {
                if (entry.Graphic != null)
                {
                    entry.Graphic.color = entry.Old;
                }
            }

            _log.Msg($"Menus restored ({_ui.Count} graphics)");
            _ui.Clear();
            return;
        }

        foreach (var img in UnityEngine.Object.FindObjectsOfType<Image>())
        {
            var c = img.color;
            if (Luma(c) >= PanelLuma)
            {
                _ui[img.Pointer] = (img, c);
                img.color = new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.35f, c.a);
            }
        }

        foreach (var t in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            var c = t.color;
            if (Luma(c) < 0.4f)
            {
                _ui[t.Pointer] = (t, c);
                t.color = new Color(1f - c.r * 0.2f, 1f - c.g * 0.2f, 1f - c.b * 0.2f, c.a);
            }
        }

        _log.Msg($"Menus darkened ({_ui.Count} graphics)");
    }

    private static float Luma(Color c) => (0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b);
}
