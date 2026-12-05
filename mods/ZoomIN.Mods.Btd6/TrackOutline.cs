using System;
using System.Collections.Generic;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Marks the bloon track on the darkened map: one band per path along the path the simulation
/// uses, light at both edges and faintly lit inside, drawn on the ground under bloons and towers.
/// The band is a LineRenderer with a texture across its width, so corners come out round without
/// computing offset curves. Built once per map; nothing runs per frame.
/// </summary>
internal sealed class TrackOutline
{
    private const int SearchFrames = 30;

    // Simulation units. The track art on Monkey Meadow is about 15 wide (checked on screen); the
    // band reaches a little past it so the dark contour lies on the grass. Paths have no width of
    // their own in the model.
    private const float BandWidth = 17f;

    // Lifts the band off the ground so the terrain does not cover it.
    private const float Lift = 0.5f;

    // Across the band (32 rows): dark contour, bright edge, faintly lit inside. The contour keeps
    // the edge visible on light ground as well as on the darkened map.
    private const int TextureHeight = 32;
    private const int ContourRows = 2;
    private const int EdgeRows = 5;
    private static readonly Color s_contour = new(0.08f, 0.06f, 0.02f, 0.85f);
    private static readonly Color s_edge = new(1f, 0.86f, 0.3f, 1f);
    private static readonly Color s_fill = new(1f, 0.95f, 0.8f, 0.22f);

    private readonly MelonLogger.Instance _log;
    private readonly List<GameObject> _bands = new();
    private Material _material;
    // Holding the wrapper keeps a GC handle on the map, so its address cannot be reused by the
    // next map while we still compare against it.
    private Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase _mapHold;
    private IntPtr _map;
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
        if (pointer == _map && (_bands.Count == 0 || _bands[0] != null))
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
        foreach (var path in paths)
        {
            var points = path?.points;
            if (points == null || points.Length < 2)
            {
                continue;
            }

            var line = new GameObject().AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = _material;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.widthMultiplier = BandWidth;
            line.numCornerVertices = 6;
            line.numCapVertices = 4;
            line.positionCount = points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                line.SetPosition(i, ToWorld(points[i].point));
            }

            _bands.Add(line.gameObject);
        }

        _log.Msg($"Track outlined: {_bands.Count} path(s)");
    }

    // The simulation's plane is x right, y down the screen, z up; the game draws it on Unity's
    // ground plane (x, z) with height on y.
    private static Vector3 ToWorld(Il2CppAssets.Scripts.Simulation.SMath.Vector3 p) => new(p.x, p.z + Lift, -p.y);

    /// <summary>Takes the bands away, for when this part switches itself off.</summary>
    public void Hide() => SetVisible(false);

    private void SetVisible(bool visible)
    {
        foreach (var band in _bands)
        {
            if (band != null)
            {
                band.SetActive(visible);
            }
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
        foreach (var band in _bands)
        {
            if (band != null)
            {
                UnityEngine.Object.Destroy(band);
            }
        }

        _bands.Clear();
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

        var texture = new Texture2D(1, TextureHeight)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
        for (var y = 0; y < TextureHeight; y++)
        {
            var fromSide = Math.Min(y, TextureHeight - 1 - y);
            var colour = fromSide < ContourRows ? s_contour
                : fromSide < ContourRows + EdgeRows ? s_edge
                : s_fill;
            texture.SetPixel(0, y, colour);
        }

        texture.Apply();

        // Survives UnloadUnusedAssets between scenes, like the other parts' own objects.
        _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
        return true;
    }
}
