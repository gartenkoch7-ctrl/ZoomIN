using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike: the map shader ignores _Color, so every map texture is drawn once into a darker copy on
/// the GPU (Graphics.Blit with a tinted sprite material) and the material gets the copy. Toggle.
/// </summary>
internal sealed class MapBlit
{
    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, (Material Mat, Texture Old)> _swapped = new();
    private readonly Dictionary<IntPtr, RenderTexture> _copies = new();
    private Material _tint;

    public MapBlit(MelonLogger.Instance log) => _log = log;

    public float Factor { get; set; } = 0.42f;

    public void Forget()
    {
        _swapped.Clear();
        _copies.Clear();
    }

    public void Toggle()
    {
        if (_swapped.Count > 0)
        {
            foreach (var entry in _swapped.Values)
            {
                if (entry.Mat != null)
                {
                    entry.Mat.mainTexture = entry.Old;
                }
            }

            _log.Msg($"Map textures restored ({_swapped.Count} materials)");
            _swapped.Clear();
            return;
        }

        _tint ??= new Material(Shader.Find("Sprites/Default"));
        _tint.color = new Color(Factor, Factor, Factor, 1f);
        foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            if (!SceneDump.PathOf(r.transform).StartsWith("Map/", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || !mat.HasProperty("_MainTex") || mat.mainTexture == null || _swapped.ContainsKey(mat.Pointer))
                {
                    continue;
                }

                var source = mat.mainTexture;
                if (!_copies.TryGetValue(source.Pointer, out var copy))
                {
                    copy = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = true };
                    Graphics.Blit(source, copy, _tint);
                    _copies[source.Pointer] = copy;
                }

                _swapped[mat.Pointer] = (mat, source);
                mat.mainTexture = copy;
            }
        }

        _log.Msg($"Map textures darkened ({_swapped.Count} materials, {_copies.Count} textures)");
    }
}
