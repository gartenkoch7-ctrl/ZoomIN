using System.IO;
using MelonLoader;
using UnityEngine;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike only: renders every camera into one texture and writes it as PNG, because desktop
/// capture of the game window comes out black here and ScreenCapture fails through the interop.
/// Screen-space UI canvases are not in it; the map and everything in the world are.
/// </summary>
internal sealed class Screenshot
{
    private readonly MelonLogger.Instance _log;

    public Screenshot(MelonLogger.Instance log) => _log = log;

    /// <summary>
    /// The finished frame with the overlay UI: read from the back buffer at the end of the frame
    /// (ScreenCapture.CaptureScreenshot fails through the interop).
    /// </summary>
    public System.Collections.IEnumerator WriteScreen(string file)
    {
        yield return new WaitForEndOfFrame();
        var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(file, ImageConversion.EncodeToPNG(image));
        Object.Destroy(image);
        _log.Msg($"Screen written: {file}");
    }

    public void Write(string folder)
    {
        var width = Screen.width;
        var height = Screen.height;
        var target = new RenderTexture(width, height, 24);
        var cameras = new System.Collections.Generic.List<Camera>(Camera.allCameras);
        cameras.Sort((a, b) => a.depth.CompareTo(b.depth));
        foreach (var camera in cameras)
        {
            var old = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = old;
        }

        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = previous;

        var file = Path.Combine(folder, "shot.png");
        File.WriteAllBytes(file, ImageConversion.EncodeToPNG(image));
        Object.Destroy(image);
        target.Release();
        _log.Msg($"Screenshot written: {file} ({cameras.Count} camera(s))");
    }
}
