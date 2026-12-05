using System;
using System.Collections.Generic;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Marks the bloon track on the darkened map: a band along the paths the simulation uses, light
/// at both edges and faintly lit inside, drawn on the ground under bloons and towers. The band is
/// one textured quad over the track's ground, painted from <see cref="TrackField"/>, so crossings
/// and bends come out clean. Built once per map; nothing runs per frame.
/// </summary>
internal sealed class TrackOutline
{
    private const int SearchFrames = 30;

    // Simulation units. The track art on Monkey Meadow is about 15 wide (checked on screen); the
    // band reaches a little past it so the dark contour lies on the grass. Paths have no width of
    // their own in the model.
    private const float HalfWidth = 8.5f;

    // Lifts the band off the ground so the terrain does not cover it.
    private const float Lift = 0.5f;

    // From the outside in: dark contour, bright edge, faintly lit inside. The contour keeps the
    // edge visible on light ground as well as on the darkened map.
    private const float ContourWidth = 1.06f;
    private const float EdgeWidth = 2.66f;
    private static readonly Color s_contour = new(0.08f, 0.06f, 0.02f, 0.85f);
    private static readonly Color s_edge = new(1f, 0.86f, 0.3f, 1f);
    private static readonly Color s_fill = new(1f, 0.95f, 0.8f, 0.22f);

    private readonly MelonLogger.Instance _log;
    private readonly List<Vector3[]> _paths = new();
    private readonly GrassUnderTrack _grass = new();
    private GameObject _band;
    private Texture2D _texture;
    private Mesh _mesh;
    private Material _material;
    // Holding the wrapper keeps a GC handle on the map, so its address cannot be reused by the
    // next map while we still compare against it.
    private Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase _mapHold;
    private IntPtr _map;
    private bool _built;
    private bool _on;
    private bool _unavailable;
    private int _frames;

    public TrackOutline(MelonLogger.Instance log) => _log = log;

    public void Update(ModConfig config)
    {
        var wanted = config.Enabled && config.Track && !_unavailable;
        if (wanted != _on)
        {
            _on = wanted;
            SetVisible(wanted);
        }

        if (!_on || ++_frames % SearchFrames != 0)
        {
            return;
        }

        // InGame is a MonoBehaviour: Unity's == sees a destroyed one, ?. would not. The rest are
        // simulation objects, where ?. is right.
        var game = InGame.instance;
        var map = game == null ? null : game.bridge?.Simulation?.map;
        var pointer = map == null ? IntPtr.Zero : map.Pointer;
        if (pointer == _map && (!_built || _band != null))
        {
            return;
        }

        Clear();
        _map = pointer;
        _mapHold = map;
        if (map?.mapModel?.paths != null && (_material != null || CreateMaterial()))
        {
            Build(map.mapModel.paths);
        }
    }

    private void Build(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppAssets.Scripts.Models.Map.PathModel> paths)
    {
        _paths.Clear();
        var height = float.MinValue;
        foreach (var path in paths)
        {
            var points = path?.points;
            if (points == null || points.Length < 2)
            {
                continue;
            }

            var copy = new Vector3[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var p = points[i].point;
                copy[i] = new Vector3(p.x, p.y, p.z);
                height = Math.Max(height, p.z);
            }

            _paths.Add(copy);
        }

        if (_paths.Count == 0)
        {
            return;
        }

        var bounds = TrackField.Bounds(_paths, HalfWidth);
        var texel = TrackField.TexelFor(bounds);
        var width = Math.Max(1, (int)Math.Ceiling(bounds.width / texel));
        var rows = Math.Max(1, (int)Math.Ceiling(bounds.height / texel));
        var distances = TrackField.Distances(_paths, bounds, texel, width, rows, HalfWidth + texel);
        var pixels = new Color32[distances.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Shade(HalfWidth - distances[i], texel);
        }

        _texture = new Texture2D(width, rows, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
        _texture.SetPixels32(pixels);
        _texture.Apply(false, true);
        _material.mainTexture = _texture;

        // Texel columns and rows cover a little more than the bounds; the quad covers exactly them.
        var ground = new Rect(bounds.xMin, bounds.yMin, width * texel, rows * texel);
        _band = CreateQuad(ground, height + Lift);
        _built = true;
        var mapRoot = GameObject.Find("Map");
        var tufts = mapRoot == null ? 0 : _grass.Lower(mapRoot, _paths, HalfWidth, height + Lift);
        _log.Msg($"Track outlined: {_paths.Count} path(s), {width}x{rows} texels of {texel:0.##}, height {height:0.#}, {tufts} grass tuft(s) under the band");
    }

    // Blends across each zone border over one texel, so the borders are smooth when zoomed in.
    private static Color32 Shade(float fromSide, float texel)
    {
        var colour = new Color(0f, 0f, 0f, 0f);
        colour = Color.Lerp(colour, s_contour, Mathf.Clamp01((fromSide / texel) + 0.5f));
        colour = Color.Lerp(colour, s_edge, Mathf.Clamp01(((fromSide - ContourWidth) / texel) + 0.5f));
        colour = Color.Lerp(colour, s_fill, Mathf.Clamp01(((fromSide - ContourWidth - EdgeWidth) / texel) + 0.5f));
        return colour;
    }

    private GameObject CreateQuad(Rect ground, float height)
    {
        _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        _mesh.vertices = new[]
        {
            ToWorld(ground.xMin, ground.yMin, height),
            ToWorld(ground.xMax, ground.yMin, height),
            ToWorld(ground.xMin, ground.yMax, height),
            ToWorld(ground.xMax, ground.yMax, height),
        };
        _mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        _mesh.RecalculateBounds();

        var band = new GameObject("ZoomIN Track");
        band.AddComponent<MeshFilter>().sharedMesh = _mesh;
        band.AddComponent<MeshRenderer>().sharedMaterial = _material;
        return band;
    }

    // The simulation's plane is x right, y down the screen, z up; the game draws it on Unity's
    // ground plane (x, z) with height on y.
    private static Vector3 ToWorld(float x, float y, float height) => new(x, height, -y);

    /// <summary>Takes the band away, for when this part switches itself off.</summary>
    public void Hide() => SetVisible(false);

    private void SetVisible(bool visible)
    {
        if (_band != null)
        {
            _band.SetActive(visible);
        }

        if (!visible)
        {
            // Rebuild on the next map look-up when switched on again.
            Clear();
            _map = IntPtr.Zero;
        }
    }

    private void Clear()
    {
        _grass.Restore();
        if (_band != null)
        {
            UnityEngine.Object.Destroy(_band);
        }

        if (_texture != null)
        {
            UnityEngine.Object.Destroy(_texture);
        }

        if (_mesh != null)
        {
            UnityEngine.Object.Destroy(_mesh);
        }

        _built = false;
        _band = null;
        _texture = null;
        _mesh = null;
        _paths.Clear();
    }

    private bool CreateMaterial()
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            _unavailable = true;
            _log.Warning("Track outline unavailable: shader not found");
            return false;
        }

        // Survives UnloadUnusedAssets between scenes, like the other parts' own objects.
        _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }
}
