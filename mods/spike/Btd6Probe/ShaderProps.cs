using System.IO;
using System.Text;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>Spike: lists shader properties (and colour/float values) of renderers whose path contains a text.</summary>
internal sealed class ShaderProps
{
    private readonly MelonLogger.Instance _log;

    public ShaderProps(MelonLogger.Instance log) => _log = log;

    public void Write(string match)
    {
        var text = new StringBuilder();
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            var path = Path(r.transform);
            if (!path.Contains(match))
            {
                continue;
            }

            text.AppendLine(path);
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || mat.shader == null)
                {
                    continue;
                }

                var shader = mat.shader;
                text.AppendLine($"  mat={mat.name} shader={shader.name}");
                var count = shader.GetPropertyCount();
                for (var i = 0; i < count; i++)
                {
                    var id = shader.GetPropertyNameId(i);
                    var type = shader.GetPropertyType(i);
                    var value = type switch
                    {
                        UnityEngine.Rendering.ShaderPropertyType.Color => mat.GetColor(id).ToString(),
                        UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range => mat.GetFloat(id).ToString("0.###"),
                        UnityEngine.Rendering.ShaderPropertyType.Texture => mat.GetTexture(id) == null ? "-" : mat.GetTexture(id).name,
                        _ => "",
                    };
                    text.AppendLine($"    {shader.GetPropertyName(i)} {type} {value}");
                }
            }
        }

        var file = System.IO.Path.Combine(MelonEnvironment.UserDataDirectory, "ZoomINProbe", "props.txt");
        File.WriteAllText(file, text.ToString());
        _log.Msg($"Props written: {file}");
    }

    private static string Path(Transform t)
    {
        var path = t.name;
        for (var p = t.parent; p != null; p = p.parent)
        {
            path = p.name + "/" + path;
        }

        return path;
    }
}
