using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// The role of each sprite (<see cref="PanelNames"/>), remembered per sprite so the UI scan does
/// not read every name again a few times a second.
/// </summary>
internal sealed class UiRoleCache
{
    private readonly Dictionary<IntPtr, UiRole> _roles = new();

    public UiRole RoleOf(Sprite sprite)
    {
        if (sprite == null)
        {
            return UiRole.Keep;
        }

        if (!_roles.TryGetValue(sprite.Pointer, out var role))
        {
            role = PanelNames.RoleOf(sprite.name);
            _roles[sprite.Pointer] = role;
        }

        return role;
    }

    // Keyed by native pointers; once a sprite is unloaded (scene change) its address may be reused
    // by another sprite, e.g. a button. Rebuilding now and then costs one name lookup per sprite.
    public void Clear() => _roles.Clear();
}
