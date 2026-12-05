using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Darkens the map (and the scenery behind the main menu) and keeps its hue. The map shader ignores _Color, so each map texture is drawn
/// once into a darker copy on the GPU (Blit with a tinted sprite material) and its material gets
/// the copy. Nothing runs per frame; the copies go when the map goes. Everything under the "Map"
/// root is map (terrain, props, trees); bloons, towers and projectiles live under "Engine".
/// </summary>
internal sealed class MapDarkener
{
    private const int SearchFrames = 10;
    private const int RecheckFrames = 120;
    private static readonly string[] s_roots = { "Map", "MainMenuWorld" };

    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, (Material Mat, Texture Original)> _swapped = new();
    private readonly Dictionary<IntPtr, (RenderTexture Copy, Texture Original, HideFlags Flags)> _copies = new();
    private readonly ColourTint _colours = new();
    private Material _tint;
    private float _factor = 1f;
    private int _frames;
    private int _rendererCount = -1;
    // Instance id, not the native address: ids are never reused in a session, addresses may be
    // (a quick scene change would then skip Restore and leak the copies of the old map).
    private int _root;

    public MapDarkener(MelonLogger.Instance log) => _log = log;

    /// <summary>Call every frame; applies to a new map and to map parts that appear later.</summary>
    public void Update(ModConfig config)
    {
        var wanted = config.Enabled ? config.MapFactor : 1f;
        if (Math.Abs(wanted - _factor) > 0.001f)
        {
            Restore();
            _factor = wanted;
            _rendererCount = -1;
        }

        // Look often until a map is darkened (a freshly loaded map should not stay bright for
        // long), then rarely, for parts that appear later.
        var every = _swapped.Count == 0 ? SearchFrames : RecheckFrames;
        if (_factor >= 0.999f || ++_frames % every != 0)
        {
            return;
        }

        var root = FindRoot();
        if (root == null || root.GetInstanceID() != _root)
        {
            // Another scene: put back what is still alive, then start over with the new one.
            Restore();
            _root = root == null ? 0 : root.GetInstanceID();
            if (root == null)
            {
                return;
            }
        }

        RepairLost();
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == _rendererCount)
        {
            return;
        }

        _rendererCount = renderers.Length;
        // Unity's UnloadUnusedAssets destroys a material no renderer uses at the next scene
        // change; the C# wrapper stays and fails (NullReferenceException in the spike). Keep it.
        if (_tint == null)
        {
            _tint = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }

        _tint.color = new Color(_factor, _factor, _factor, 1f);
        foreach (var r in renderers)
        {
            foreach (var mat in r.sharedMaterials)
            {
                // Characters in the main menu (monkeys, chest) use the outline shader: they stay
                // as bright as the bloons and towers in a game.
                if (mat != null && mat.shader != null && !mat.shader.name.Contains("Outline", StringComparison.Ordinal))
                {
                    Swap(mat);
                }
            }
        }

        _log.Msg($"Background darkened: {_swapped.Count} materials, {_copies.Count} textures, {_colours.Count} colour materials, factor {_factor:0.00}");
    }

    // A RenderTexture loses its contents when the graphics device is reset (fullscreen toggle,
    // resolution change, driver reset); the map would turn black until the next scene.
    private void RepairLost()
    {
        foreach (var (copy, original, _) in _copies.Values)
        {
            if (copy != null && original != null && !copy.IsCreated())
            {
                Graphics.Blit(original, copy, _tint);
            }
        }
    }

    // The map of a game, else the scenery behind the main menu.
    private static GameObject FindRoot()
    {
        foreach (var name in s_roots)
        {
            var root = GameObject.Find(name);
            if (root != null)
            {
                return root;
            }
        }

        return null;
    }

    /// <summary>Puts every original texture back (switched off, or another factor).</summary>
    public void Restore()
    {
        foreach (var entry in _swapped.Values)
        {
            if (entry.Mat != null)
            {
                entry.Mat.mainTexture = entry.Original;
            }
        }

        _colours.Restore();
        Forget();
    }

    private void Swap(Material mat)
    {
        if (mat == null || _swapped.ContainsKey(mat.Pointer))
        {
            return;
        }

        var source = mat.HasProperty("_MainTex") ? mat.mainTexture : null;
        if (source == null || source.width <= 0 || source.height <= 0)
        {
            // Water and shore waves are shader graphs coloured by properties, not by a texture.
            // Only those: a built-in material without texture (Sprites-Default) is shared with
            // bloons and towers, which must stay original.
            if (mat.shader.name.StartsWith("Shader Graphs/", StringComparison.Ordinal))
            {
                _colours.Apply(mat, _factor);
            }

            return;
        }

        // An instance the game made from an already swapped material carries our copy: remember
        // the real original for it instead of darkening the copy a second time.
        if (OriginalOfCopy(source) is { } original)
        {
            _swapped[mat.Pointer] = (mat, original);
            return;
        }

        if (!_copies.TryGetValue(source.Pointer, out var entry))
        {
            var copy = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32)
            {
                useMipMap = true,
                autoGenerateMips = true,
                wrapMode = source.wrapMode,
                filterMode = source.filterMode,
                hideFlags = HideFlags.HideAndDontSave,
            };
            Graphics.Blit(source, copy, _tint);

            // Once no material uses the original, Unity unloads it at the next scene change
            // (UnloadUnusedAssets) and switching off would show white instead of the texture
            // (seen in the spike: white palm trees). Keep it loaded while it is swapped out.
            entry = (copy, source, source.hideFlags);
            source.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            _copies[source.Pointer] = entry;
        }

        _swapped[mat.Pointer] = (mat, source);
        mat.mainTexture = entry.Copy;
    }

    // Few textures per map, so a scan is cheaper than a second index to keep in step.
    private Texture OriginalOfCopy(Texture texture)
    {
        foreach (var (copy, original, _) in _copies.Values)
        {
            if (copy != null && copy.Pointer == texture.Pointer)
            {
                return original;
            }
        }

        return null;
    }

    private void Forget()
    {
        foreach (var (copy, original, flags) in _copies.Values)
        {
            if (original != null)
            {
                original.hideFlags = flags;
            }

            if (copy != null)
            {
                copy.Release();
                UnityEngine.Object.Destroy(copy);
            }
        }

        _swapped.Clear();
        _copies.Clear();
        _rendererCount = -1;
    }
}
