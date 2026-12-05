using System;
using MelonLoader;
using ZoomIN.Mods.Btd6;

[assembly: MelonInfo(typeof(Btd6Mod), "ZoomIN – Bloons TD 6", "1.0.0", "ZoomIN contributors", "https://github.com/gartenkoch7-ctrl/ZoomIN")]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Accessibility adaptation for Bloons TD 6, installed and switched by ZoomIN (M20, ADR-0034):
/// dark map with its hue kept, dark panels with light text, a light rim around bloons, a light band along the track. Changes
/// colours only and gives no advantage in the game. Leaves the game's own "modded client" popup
/// alone. A failing part switches itself off; the game keeps running.
/// If set in ZoomIN, a larger pointer on top of everything (no advantage either).
/// </summary>
public sealed class Btd6Mod : MelonMod
{
    private ConfigWatcher _config;
    private CursorOverlay _cursor;
    private bool _cursorFailed;
    private MapDarkener _map;
    private PanelDarkener _panels;
    private BloonOutline _outline;
    private TrackOutline _track;
    private bool _mapFailed;
    private bool _panelsFailed;
    private bool _outlineFailed;
    private bool _trackFailed;

    public override void OnInitializeMelon()
    {
        _config = new ConfigWatcher();
        _cursor = new CursorOverlay(LoggerInstance);
        _map = new MapDarkener(LoggerInstance);
        _panels = new PanelDarkener(LoggerInstance);
        _outline = new BloonOutline(LoggerInstance);
        _track = new TrackOutline(LoggerInstance);
        LoggerInstance.Msg($"Config: {_config.Current}");
    }

    public override void OnUpdate()
    {
        if (_config.Poll())
        {
            LoggerInstance.Msg($"Config changed: {_config.Current}");
        }

        var config = _config.Current;
        _cursorFailed = _cursorFailed || !Safely("cursor", () => _cursor.Update(config), () => _cursor.Hide());
        _mapFailed = _mapFailed || !Safely("map", () => _map.Update(config), () => _map.Restore());
        _panelsFailed = _panelsFailed || !Safely("panels", () => _panels.Update(config), () => _panels.Restore());
        _outlineFailed = _outlineFailed || !Safely("outline", () => _outline.Update(config), () => _outline.Hide());
        _trackFailed = _trackFailed || !Safely("track", () => _track.Update(config), () => _track.Hide());
    }

    private bool Safely(string part, Action action, Action undo)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            // A game update may change what the parts rely on; one broken part must not take the
            // others (or the game) down, and must not flood the log every frame.
            LoggerInstance.Error($"{part} switched off: {ex}");
            Undo(part, undo);
            return false;
        }
    }

    // A part that switches itself off takes its changes back as far as it still can, so the game
    // is not left half dark or with rims that no longer follow their bloons.
    private void Undo(string part, Action undo)
    {
        try
        {
            undo();
        }
        catch (Exception ex)
        {
            LoggerInstance.Error($"{part} could not be undone: {ex}");
        }
    }
}
