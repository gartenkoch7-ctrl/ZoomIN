using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Buttons whose colour is painted into their image (<see cref="UiRole.Button"/>: the light blue
/// buttons in the game, green and red buttons, the wooden rings of the main menu; not the round
/// picture buttons, see <see cref="PanelNames"/>). A colour on the image would darken the symbol as well, so the mod makes a copy of
/// the sprite with only the button colour darker (<see cref="ButtonPixels"/>) and shows that copy.
/// One copy per sprite, made when it is first seen; switching off puts the game's sprites back.
/// </summary>
internal sealed class ButtonRecolour
{
    private const string Suffix = " (ZoomIN)";

    // Sprite name → copy, or null when the sprite has no clear button colour or cannot be read.
    // By name, not by native pointer: after a scene change a pointer may belong to another sprite.
    private readonly Dictionary<string, Sprite> _copies = new(StringComparer.Ordinal);
    private readonly Dictionary<IntPtr, (Image Image, Sprite Original, Sprite Copy)> _shown = new();
    private readonly List<IntPtr> _dead = new();

    public int Count => _shown.Count;

    public int Copies => _copies.Count;

    /// <summary>Shows the darker copy; false if the sprite has none (no button colour painted in).</summary>
    public bool Apply(Image img)
    {
        var sprite = img.sprite;
        var name = sprite.name;
        if (name.EndsWith(Suffix, StringComparison.Ordinal))
        {
            return true;
        }

        if (!_copies.TryGetValue(name, out var copy))
        {
            copy = CreateCopy(sprite);
            _copies[name] = copy;
        }

        if (copy == null)
        {
            return false;
        }

        _shown[img.Pointer] = (img, sprite, copy);
        img.sprite = copy;
        return true;
    }

    /// <summary>The image no longer shows a button (the game set another sprite): forget it.</summary>
    public void Release(Image img)
    {
        if (_shown.Remove(img.Pointer, out var entry) && img.sprite == entry.Copy)
        {
            img.sprite = entry.Original;
        }
    }

    public void RestoreAll()
    {
        foreach (var (image, original, copy) in _shown.Values)
        {
            if (image != null && image.sprite == copy)
            {
                image.sprite = original;
            }
        }

        _shown.Clear();
        foreach (var copy in _copies.Values)
        {
            if (copy != null)
            {
                UnityEngine.Object.Destroy(copy.texture);
                UnityEngine.Object.Destroy(copy);
            }
        }

        _copies.Clear();
    }

    public void Prune()
    {
        _dead.Clear();
        foreach (var pair in _shown)
        {
            if (pair.Value.Image == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _shown.Remove(key);
        }
    }

    // Reads the sprite's part of its (unreadable) atlas through a render texture. Atlas sprites
    // are often trimmed (the transparent margin is not stored), so the part is put back at its
    // place in a texture of the sprite's full size, and the copy lines up with the original.
    private static Sprite CreateCopy(Sprite sprite)
    {
        var source = sprite.texture;
        var full = sprite.rect;
        var part = sprite.textureRect;
        var width = (int)full.width;
        var height = (int)full.height;
        if (source == null || width <= 0 || height <= 0 || part.width < 1 || part.height < 1
            || (sprite.packed && sprite.packingRotation != SpritePackingRotation.None))
        {
            return null;
        }

        var left = Mathf.FloorToInt(part.x);
        var bottom = Mathf.FloorToInt(part.y);
        var offset = sprite.textureRectOffset;
        var x = Mathf.Clamp(Mathf.RoundToInt(offset.x - (part.x - left)), 0, width - 1);
        var y = Mathf.Clamp(Mathf.RoundToInt(offset.y - (part.y - bottom)), 0, height - 1);
        var w = Math.Min(Math.Min(Mathf.CeilToInt(part.xMax) - left, source.width - left), width - x);
        var h = Math.Min(Math.Min(Mathf.CeilToInt(part.yMax) - bottom, source.height - bottom), height - y);

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = source.filterMode,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(new Color32[width * height]);
        var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, target);
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        texture.ReadPixels(new Rect(left, bottom, w, h), x, y);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);

        var pixels = System.Linq.Enumerable.ToArray(texture.GetPixels32());
        if (!ButtonPixels.Darken(pixels, width, height))
        {
            UnityEngine.Object.Destroy(texture);
            return null;
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var pivot = new Vector2(sprite.pivot.x / width, sprite.pivot.y / height);
        var copy = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, sprite.border);
        copy.name = sprite.name + Suffix;
        copy.hideFlags = HideFlags.HideAndDontSave;
        return copy;
    }
}
