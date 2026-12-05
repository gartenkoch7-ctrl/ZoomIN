using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MelonLoader;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike only: why some texts look dark or off-white. Writes every visible TMP text with its colour,
/// colour tags in the string, vertex gradient, material colours and whether its colour changed since
/// the last call (animated).
/// </summary>
internal sealed class TextProbe
{
    private static readonly Regex s_tags = new("<#[0-9a-fA-F]{3,8}>|<color=[^>]+>", RegexOptions.Compiled);
    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<System.IntPtr, Color> _last = new();

    public TextProbe(MelonLogger.Instance log) => _log = log;

    public void Write(string folder)
    {
        var text = new StringBuilder();
        foreach (var t in Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            if (!t.isActiveAndEnabled)
            {
                continue;
            }

            var c = t.color;
            var changed = _last.TryGetValue(t.Pointer, out var before) && before != c ? $" CHANGED from {before}" : "";
            _last[t.Pointer] = c;
            var raw = t.text ?? "";
            var tags = string.Join(" ", MatchesOf(raw));
            var shown = raw.Length > 40 ? raw[..40] : raw;
            text.AppendLine($"{SceneDump.PathOf(t.transform)}");
            text.AppendLine($"    colour={c}{changed} gradient={t.enableVertexGradient} overrideTags={t.overrideColorTags} tags=[{tags}]");
            text.AppendLine($"    mat={(t.fontSharedMaterial != null ? t.fontSharedMaterial.name : "-")} {MaterialColours(t.fontSharedMaterial)} text='{shown.Replace('\n', ' ')}'");
        }

        var file = Path.Combine(folder, "texts.txt");
        File.WriteAllText(file, text.ToString());
        _log.Msg($"Texts written: {file}");
    }

    private static IEnumerable<string> MatchesOf(string raw)
    {
        foreach (Match m in s_tags.Matches(raw))
        {
            yield return m.Value;
        }
    }

    private static string MaterialColours(Material mat)
    {
        if (mat == null)
        {
            return "";
        }

        var shader = mat.shader;
        var parts = new List<string>();
        for (var i = 0; i < shader.GetPropertyCount(); i++)
        {
            if (shader.GetPropertyType(i) == ShaderPropertyType.Color)
            {
                parts.Add($"{shader.GetPropertyName(i)}={mat.GetColor(shader.GetPropertyNameId(i))}");
            }
        }

        return string.Join(" ", parts);
    }
}
