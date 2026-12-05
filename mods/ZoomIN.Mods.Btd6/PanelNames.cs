using System;

namespace ZoomIN.Mods.Btd6;

/// <summary>What the mod does with a UI sprite, decided by its name.</summary>
internal enum UiRole
{
    /// <summary>Left as it is: icons, most buttons, the other effects.</summary>
    Keep,

    /// <summary>Panel background: darker with its hue kept.</summary>
    Panel,

    /// <summary>
    /// Nearly black: blue buttons (white text on light blue was hard to read) and the coloured
    /// boards and class tabs of the monkey list (white, green, purple, gold per class) and the
    /// blue upgrade tiles, so the monkey and upgrade icons stand out cleanly.
    /// </summary>
    Black,

    /// <summary>Decoration of the upgrade view (rays, patterns, glittering stars): not drawn.</summary>
    Hide,
}

/// <summary>
/// Which UI sprites are panel backgrounds, by name (seen in the spike: MainBGPanelBlueNotches,
/// SmallFrameThin, BrownInsertPanel, InsertPanelWhiteRound, SmallSquareWhite …). Buttons, icons
/// and effects are never panels, even if their name also says "Panel".
/// </summary>
internal static class PanelNames
{
    // Seen in the game (2026-12-05): BlueBtn, BlueBtnSquare, BlueBtnCircleSmall, BlueBtnLong;
    // TowerContainerPrimary/Military/Magic/Support/Hero; UpgradeContainerBlue (upgrade view);
    // the class tabs of the monkey list PrimaryBtn, MilitaryBtn, MagicBtn, SupportBtn.
    private static readonly string[] s_black =
    {
        "BlueBtn", "TowerContainer", "ContainerBlue", "PrimaryBtn", "MilitaryBtn", "MagicBtn", "SupportBtn",
    };

    // Upgrade view: GodRay, GodRaySmallUi, paragonpattern01/02, GlowSkillStarParagon(Text).
    private static readonly string[] s_hide = { "GodRay", "paragonpattern", "GlowSkillStar" };
    private static readonly string[] s_panel = { "Panel", "Insert", "BG", "Frame", "SmallSquareWhite", "Window", "Container" };
    private static readonly string[] s_keep = { "Btn", "Button", "Icon", "Pip", "Glow", "Ray", "Star", "Medal", "Tower", "Sparkle" };

    public static UiRole RoleOf(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return UiRole.Keep;
        }

        if (ContainsAny(name, s_black))
        {
            return UiRole.Black;
        }

        if (ContainsAny(name, s_hide))
        {
            return UiRole.Hide;
        }

        return !ContainsAny(name, s_keep) && ContainsAny(name, s_panel) ? UiRole.Panel : UiRole.Keep;
    }

    private static bool ContainsAny(string name, string[] parts)
    {
        foreach (var part in parts)
        {
            if (name.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
