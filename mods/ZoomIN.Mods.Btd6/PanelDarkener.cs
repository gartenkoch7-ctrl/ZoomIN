using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Menus and popups: panel backgrounds (the light blue and brown boards) get darker with their hue
/// kept, grey and dull texts turn pure white (see <see cref="TextColours"/>); blue buttons, the
/// class boards of the tower list and the blue upgrade tiles turn nearly black; rays, patterns
/// and other decoration (glitter, sparkles, pulsing glows) are switched off; other buttons get
/// their own colour darker with the symbol kept bright (<see cref="ButtonRecolour"/>); icons get a
/// thin light outline (<see cref="IconOutliner"/>).
/// Popups appear at any time, so the UI is looked at a few times a second; each graphic is
/// changed once and changed again only if the game sets a new colour.
/// </summary>
internal sealed class PanelDarkener
{
    // Two full UI searches; about six times a second at 60 fps keeps a new popup from flashing
    // light for long without searching every frame.
    private const int ScanFrames = 10;
    private const int PruneScans = 30;
    private const float PanelFactor = 0.38f;

    // Not fully black: the edges of the button and board sprites stay faintly visible.
    private const float BlackFactor = 0.1f;

    private readonly MelonLogger.Instance _log;
    private readonly Dictionary<IntPtr, Entry> _changed = new();
    private readonly UiRoleCache _roles = new();
    private readonly EffectHider _effects = new();
    private readonly DrivenColours _driven = new();
    private readonly IconOutliner _icons = new();
    private readonly ButtonRecolour _buttons = new();
    private readonly List<IntPtr> _dead = new();
    private bool _on;
    private int _frames;
    private int _scans;

    public PanelDarkener(MelonLogger.Instance log) => _log = log;

    public void Update(ModConfig config)
    {
        var wanted = config.Enabled && config.Panels;
        if (wanted != _on)
        {
            _on = wanted;
            if (!wanted)
            {
                Restore();
                return;
            }
        }

        if (!_on || ++_frames % ScanFrames != 0)
        {
            return;
        }

        var hidden = _effects.Count;
        var driven = _driven.Count;
        var icons = _icons.Count;
        var buttons = _buttons.Count;
        foreach (var img in UnityEngine.Object.FindObjectsOfType<Image>())
        {
            var role = _roles.RoleOf(img.sprite);
            if (role != UiRole.Icon)
            {
                // The game swapped an icon for another kind of sprite: no outline on that.
                _icons.Remove(img);
            }

            if (role != UiRole.Button)
            {
                _buttons.Release(img);
            }
            else if (!_buttons.Apply(img))
            {
                // No colour painted into the sprite: a white sprite tinted by the image colour
                // (the light blue reset buttons) is darkened like a panel, its symbol is a child
                // image and stays bright. Grey or white buttons stay as they are.
                role = ButtonPixels.IsTint(img.color) ? UiRole.Panel : UiRole.Keep;
            }

            if (role == UiRole.Hide)
            {
                _driven.Release(img);
                _effects.Hide(img);
            }
            else if (role is UiRole.Keep or UiRole.Icon or UiRole.Button)
            {
                // These keep the game's colour; icons get an outline, buttons show a darker copy.
                Release(img);
                if (role == UiRole.Icon)
                {
                    _icons.Add(img);
                }
            }
            else if (_driven.Contains(img))
            {
                _driven.Refresh(img);
            }
            else
            {
                Apply(img, Changed(img.color, role), role);
            }
        }

        foreach (var text in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
        {
            var c = text.color;
            if (TextColours.ShouldBeWhite(c))
            {
                Apply(text, TextColours.White(c), UiRole.Keep);
            }
        }

        // Once per new screen, not per frame: tells from the log what the mod found there.
        if (_effects.Count > hidden || _driven.Count > driven || _icons.Count > icons || _buttons.Count > buttons)
        {
            _log.Msg($"UI: {_effects.Count} effect(s) hidden, {_driven.Count} animated graphic(s) darkened, "
                + $"{_icons.Count} icon(s) outlined, {_buttons.Count} button(s) recoloured ({_buttons.Copies} sprite copies)");
        }

        if (++_scans % PruneScans == 0)
        {
            Prune();
        }
    }

    public void Restore()
    {
        foreach (var entry in _changed.Values)
        {
            if (entry.Graphic != null && entry.Graphic.color == entry.Applied)
            {
                entry.Graphic.color = entry.Original;
            }
        }

        _log.Msg($"Panels restored: {_changed.Count}, animated {_driven.Count}, effects shown again: {_effects.Count}, "
            + $"outlines removed: {_icons.Count}, buttons restored: {_buttons.Count}");
        _changed.Clear();
        _icons.RemoveAll();
        _buttons.RestoreAll();
        _driven.RestoreAll();
        _effects.ShowAll();
    }

    // The game swapped the sprite for one the mod leaves alone (a blue tile turned green after a
    // purchase, a toggle button changed colour): give the game its colour back, so the new
    // sprite is not drawn nearly black, and switch a hidden effect on again.
    private void Release(Image img)
    {
        if (_changed.Remove(img.Pointer, out var entry) && img.color == entry.Applied)
        {
            img.color = entry.Original;
        }

        _driven.Release(img);
        _effects.Show(img);
    }

    private void Apply(Graphic graphic, Color applied, UiRole role)
    {
        var current = graphic.color;
        var original = current;
        if (_changed.TryGetValue(graphic.Pointer, out var entry))
        {
            if (current == entry.Applied)
            {
                if (entry.Role == role)
                {
                    return;
                }

                // Same graphic, new sprite of another kind (a panel became a blue button): the
                // colour is still ours, so start again from the game's colour.
                original = entry.Original;
                applied = role != UiRole.Keep ? Changed(original, role) : applied;
            }
            else if (role != UiRole.Keep && current == entry.Original)
            {
                // Back to exactly the old colour: an animation writes it every frame, so a colour
                // set here would not last. Darken through the canvas renderer instead.
                _changed.Remove(graphic.Pointer);
                _driven.Take(graphic, role == UiRole.Black ? BlackFactor : PanelFactor);
                return;
            }
            else
            {
                // The game set a colour of its own (hover, state change): that is the new original.
                applied = role != UiRole.Keep ? Changed(current, role) : applied;
            }
        }

        _changed[graphic.Pointer] = new Entry(graphic, original, applied, role);
        graphic.color = applied;
    }

    private void Prune()
    {
        _roles.Clear();
        _dead.Clear();
        foreach (var pair in _changed)
        {
            if (pair.Value.Graphic == null)
            {
                _dead.Add(pair.Key);
            }
        }

        foreach (var key in _dead)
        {
            _changed.Remove(key);
        }

        _driven.Prune();
        _effects.Prune();
        _icons.Prune();
        _buttons.Prune();
    }

    private static Color Changed(Color c, UiRole role)
    {
        var factor = role == UiRole.Black ? BlackFactor : PanelFactor;
        return new Color(c.r * factor, c.g * factor, c.b * factor, c.a);
    }

    private readonly record struct Entry(Graphic Graphic, Color Original, Color Applied, UiRole Role);
}
