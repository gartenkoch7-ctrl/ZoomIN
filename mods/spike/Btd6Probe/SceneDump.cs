using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>Writes cameras, renderers, canvases and UI images of the running scene to UserData.</summary>
internal sealed class SceneDump
{
    private readonly MelonLogger.Instance _log;

    public SceneDump(MelonLogger.Instance log) => _log = log;

    public void Write()
    {
        var text = new StringBuilder();
        Cameras(text);
        Renderers(text);
        Canvases(text);
        Images(text);
        Texts(text);

        var folder = Path.Combine(MelonEnvironment.UserDataDirectory, "ZoomINProbe");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"dump-{DateTime.Now:HHmmss}.txt");
        File.WriteAllText(file, text.ToString());

        // Screenshots from outside show the game black; Unity writes the frame itself at the end of it.
        var shot = Path.ChangeExtension(file, ".png");
        // ScreenCapture fails through the interop (MissingMethodException), spike finding.
        _ = shot;
        _log.Msg($"Dump written: {file} (+ {Path.GetFileName(shot)})");
    }

    internal static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (var cur = t; cur != null; cur = cur.parent)
        {
            parts.Add(cur.name);
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    private static void Cameras(StringBuilder text)
    {
        text.AppendLine("## Cameras");
        foreach (var cam in Camera.allCameras)
        {
            text.AppendLine($"{PathOf(cam.transform)} depth={cam.depth} mask=0x{cam.cullingMask:X8} ortho={cam.orthographic} target={(cam.targetTexture != null ? cam.targetTexture.name : "-")}");
        }
    }

    private static void Renderers(StringBuilder text)
    {
        text.AppendLine("## Renderers (grouped by layer | type | shader)");
        var groups = new Dictionary<string, List<string>>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            var mat = r.sharedMaterial;
            var shader = mat != null && mat.shader != null ? mat.shader.name : "-";
            var key = $"{LayerMask.LayerToName(r.gameObject.layer)} | {r.GetIl2CppType().Name} | {shader}";
            if (!groups.TryGetValue(key, out var list))
            {
                list = new List<string>();
                groups[key] = list;
            }

            list.Add($"{PathOf(r.transform)} sort={r.sortingLayerName}:{r.sortingOrder} mat={(mat != null ? mat.name : "-")} tex={TextureOf(mat)} props={Props(mat)}");
        }

        foreach (var pair in groups.OrderBy(p => p.Key))
        {
            text.AppendLine($"### {pair.Key} ({pair.Value.Count})");
            foreach (var line in pair.Value.Take(40))
            {
                text.AppendLine("  " + line);
            }
        }
    }

    private static void Canvases(StringBuilder text)
    {
        text.AppendLine("## Canvases");
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>())
        {
            if (c.isRootCanvas)
            {
                text.AppendLine($"{PathOf(c.transform)} mode={c.renderMode} order={c.sortingOrder} layer={c.sortingLayerName}");
            }
        }
    }

    private static void Images(StringBuilder text)
    {
        text.AppendLine("## UI images (sprite | colour | count)");
        var counts = new Dictionary<string, int>();
        foreach (var img in UnityEngine.Object.FindObjectsOfType<Image>())
        {
            var sprite = img.sprite != null ? img.sprite.name : "-";
            var key = $"{sprite} | {img.color} | mat={(img.material != null ? img.material.name : "-")}";
            counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
        }

        foreach (var pair in counts.OrderByDescending(p => p.Value).Take(150))
        {
            text.AppendLine($"  {pair.Value,4}  {pair.Key}");
        }
    }

    private static void Texts(StringBuilder text)
    {
        text.AppendLine("## TMP texts (colour | font | count)");
        var counts = new Dictionary<string, int>();
        foreach (var t in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            var key = $"{t.color} | {(t.font != null ? t.font.name : "-")} | mat={(t.fontSharedMaterial != null ? t.fontSharedMaterial.name : "-")}";
            counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
        }

        foreach (var pair in counts.OrderByDescending(p => p.Value).Take(60))
        {
            text.AppendLine($"  {pair.Value,4}  {pair.Key}");
        }
    }

    private static string TextureOf(Material mat)
    {
        if (mat == null || !mat.HasProperty("_MainTex") || mat.mainTexture == null)
        {
            return "-";
        }

        var tex = mat.mainTexture;
        return $"{tex.name}({tex.width}x{tex.height})";
    }

    private static string Props(Material mat)
    {
        if (mat == null)
        {
            return "-";
        }

        var names = new[] { "_Color", "_BaseColor", "_TintColor", "_MainTex", "_BaseMap", "_OutlineColor" };
        return string.Join(",", names.Where(mat.HasProperty));
    }
}
