using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// A light rim around every bloon: a slightly larger copy of the bloon sprite, drawn behind it as a
/// solid silhouette ("GUI/Text Shader" uses only the alpha of the texture). Bloons are pooled by
/// the game, so a rim is made once per bloon object and follows its sprite while it is visible.
/// </summary>
internal sealed class BloonOutline
{
    // New bloons get their rim within a third of a second; pooled ones keep theirs.
    private const int ScanFrames = 20;
    private const float RimScale = 1.16f;
    private static readonly Color s_rim = new(1f, 1f, 0.92f, 0.9f);

    private readonly MelonLogger.Instance _log;
    private readonly List<Rim> _rims = new();
    private readonly HashSet<IntPtr> _known = new();
    private readonly HashSet<IntPtr> _rimPointers = new();
    private Material _material;
    private bool _unavailable;
    private bool _on;
    private int _frames;
    private int _layer = int.MinValue;

    public BloonOutline(MelonLogger.Instance log) => _log = log;

    public void Update(ModConfig config)
    {
        var wanted = config.Enabled && config.Outline && !_unavailable;
        if (wanted != _on)
        {
            _on = wanted;
            SetVisible(wanted);
        }

        if (!_on)
        {
            return;
        }

        if (++_frames % ScanFrames == 0)
        {
            Scan();
        }

        Follow();
    }

    /// <summary>Hides every rim (switched off, or this part failed).</summary>
    public void Hide()
    {
        _on = false;
        SetVisible(false);
    }

    private void Scan()
    {
        if (_material == null && !CreateMaterial())
        {
            return;
        }

        var sprites = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
        if (_layer == int.MinValue && !FindLayer(sprites))
        {
            return;
        }

        foreach (var sprite in sprites)
        {
            if (sprite.sortingLayerID != _layer || _rimPointers.Contains(sprite.Pointer) || !_known.Add(sprite.Pointer))
            {
                continue;
            }

            // Unity calls that take a string (GameObject name, NameToID) fail through this game's
            // interop (MissingMethodException in the spike), so the rim stays unnamed and is known
            // by its pointer instead.
            var rim = new GameObject();
            rim.transform.SetParent(sprite.transform, false);
            rim.transform.localScale = new Vector3(RimScale, RimScale, 1f);
            var renderer = rim.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = _material;
            renderer.color = s_rim;
            renderer.sortingLayerID = _layer;
            renderer.enabled = false;
            _rimPointers.Add(renderer.Pointer);
            _rims.Add(new Rim(sprite, renderer));
        }
    }

    // SortingLayer.layers is stripped from this game build, so the id is read from the first bloon
    // on screen; until one shows up there is nothing to outline anyway.
    private bool FindLayer(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<SpriteRenderer> sprites)
    {
        foreach (var sprite in sprites)
        {
            if (sprite.sortingLayerName == "Bloons")
            {
                _layer = sprite.sortingLayerID;
                return true;
            }
        }

        return false;
    }

    private void Follow()
    {
        for (var i = _rims.Count - 1; i >= 0; i--)
        {
            var rim = _rims[i];
            if (rim.Bloon == null || rim.Renderer == null)
            {
                // Forget the addresses too: il2cpp may reuse them for a new bloon, which must
                // then get a rim of its own.
                _known.Remove(rim.BloonPointer);
                _rimPointers.Remove(rim.RimPointer);
                _rims.RemoveAt(i);
                continue;
            }

            // Pooled bloons wait inactive (not visible); only visible ones cost interop calls.
            var visible = rim.Bloon.isVisible;
            if (visible != rim.Shown)
            {
                rim.Shown = visible;
                rim.Renderer.enabled = visible;
            }

            if (!visible)
            {
                continue;
            }

            var sprite = rim.Bloon.sprite;
            var spritePointer = sprite == null ? IntPtr.Zero : sprite.Pointer;
            if (spritePointer != rim.Sprite)
            {
                rim.Sprite = spritePointer;
                rim.Renderer.sprite = sprite;
            }

            rim.Renderer.flipX = rim.Bloon.flipX;
            rim.Renderer.flipY = rim.Bloon.flipY;
            rim.Renderer.sortingOrder = rim.Bloon.sortingOrder - 1;
        }
    }

    private void SetVisible(bool visible)
    {
        foreach (var rim in _rims)
        {
            if (rim.Renderer != null)
            {
                rim.Renderer.gameObject.SetActive(visible);
            }
        }
    }

    private bool CreateMaterial()
    {
        var shader = Shader.Find("GUI/Text Shader");
        if (shader == null)
        {
            // Not in this build of the game: no rims, the rest of the adaptation still works.
            _unavailable = true;
            _log.Warning("Bloon rim unavailable: shader not found");
            return false;
        }

        // Survives UnloadUnusedAssets between scenes, when no rim uses it for a moment.
        _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    private sealed class Rim
    {
        public Rim(SpriteRenderer bloon, SpriteRenderer renderer)
        {
            Bloon = bloon;
            Renderer = renderer;
            BloonPointer = bloon.Pointer;
            RimPointer = renderer.Pointer;
        }

        public SpriteRenderer Bloon { get; }

        public SpriteRenderer Renderer { get; }

        public IntPtr BloonPointer { get; }

        public IntPtr RimPointer { get; }

        public bool Shown { get; set; }

        // Sprite last given to the rim (the bloon object holds it, so the address stays valid).
        public IntPtr Sprite { get; set; }
    }
}
