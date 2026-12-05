using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// A larger pointer, sized in ZoomIN (1–4×): hides the game's own pointer over the game window and
/// draws <see cref="ArrowShape"/> at the mouse on a screen overlay canvas above every other canvas,
/// so it stays on top of the map, buttons and popups. It never takes clicks (no raycast target).
/// </summary>
internal sealed class CursorOverlay
{
    // Large enough to stay sharp at 4× on a 1440p screen; built once.
    private const int TextureSize = 256;

    // Scale 1 is the game's own pointer: no overlay, nothing hidden.
    private const float MinScale = 1.01f;

    // ArrowShape units are pixels at this screen height; taller screens get a proportionally larger arrow.
    private const float ReferenceHeight = 1080f;

    private readonly MelonLogger.Instance _log;
    private GameObject _root;
    private RectTransform _arrow;
    private Texture2D _texture;
    private float _size;
    private bool _pointerHidden;

    public CursorOverlay(MelonLogger.Instance log) => _log = log;

    public void Update(ModConfig config)
    {
        var scale = config.Enabled ? config.CursorFactor : 1f;
        if (scale < MinScale)
        {
            Hide();
            return;
        }

        if (_root == null)
        {
            Build();
        }

        var mouse = Input.mousePosition;
        if (mouse.x < 0f || mouse.y < 0f || mouse.x > Screen.width || mouse.y > Screen.height)
        {
            // Outside the window Windows draws its own pointer; ours would stick to the edge.
            Show(false);
            return;
        }

        Show(true);
        var size = ArrowShape.Extent * scale * Screen.height / ReferenceHeight;
        if (size != _size)
        {
            _size = size;
            _arrow.sizeDelta = new Vector2(size, size);
        }

        _arrow.anchoredPosition = new Vector2(mouse.x, mouse.y);
    }

    /// <summary>Takes the large pointer away and gives the game its own back (switched off, or this part failed).</summary>
    public void Hide() => Show(false);

    private void Show(bool visible)
    {
        if (_root != null && _root.activeSelf != visible)
        {
            _root.SetActive(visible);
        }

        if (visible)
        {
            // The game may show its pointer again (menus, popups), so this holds every frame.
            Cursor.visible = false;
            _pointerHidden = true;
        }
        else if (_pointerHidden)
        {
            Cursor.visible = true;
            _pointerHidden = false;
        }
    }

    private void Build()
    {
        if (_texture == null)
        {
            // Survives UnloadUnusedAssets on a scene change (see KB, IL2CPP interop). Mipmaps: the arrow
            // is shown 6–9 times smaller than the texture at low scales; without them the smooth edge
            // turns into steps. Transparent texels are black like the rim, so mips leave no halo.
            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _texture.SetPixels32(ArrowShape.Pixels(TextureSize));
            _texture.Apply(true, true);
        }

        _root = new GameObject();
        Object.DontDestroyOnLoad(_root);
        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var arrow = new GameObject();
        arrow.transform.SetParent(_root.transform, false);
        var image = arrow.AddComponent<RawImage>();
        image.texture = _texture;
        image.raycastTarget = false;
        _arrow = image.rectTransform;
        _arrow.anchorMin = Vector2.zero;
        _arrow.anchorMax = Vector2.zero;
        _arrow.pivot = ArrowShape.Pivot;
        _size = 0f;
        _log.Msg("Large pointer built");
    }
}
