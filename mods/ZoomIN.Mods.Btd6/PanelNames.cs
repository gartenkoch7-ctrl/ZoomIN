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

    /// <summary>Decoration (rays, patterns, glittering stars, sparkles, pulsing glows): not drawn.</summary>
    Hide,

    /// <summary>Icon (monkey, upgrade, coin, lives): colour kept, thin light outline added.</summary>
    Icon,

    /// <summary>
    /// Button with its colour painted into the image (light blue game buttons, green and red
    /// buttons, the wooden rings of the main menu): only that colour gets darker, the symbol
    /// stays bright (<see cref="ButtonRecolour"/>).
    /// </summary>
    Button,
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

    // Whole names only (2026-12-05): glittering stars, sparkles, the cyan glow and the pulsing
    // square glow. "SmallSquareGlowOutline" marks the selected item and stays.
    private static readonly string[] s_hideExact = { "GlowyStar", "SparkleUI", "GlowUi", "SmallSquareGlow" };

    // Light blue buttons in the game whose sprite is named like an icon (2026-12-05).
    private static readonly string[] s_button = { "ResetActivatedAbility", "ResetPopCount" };

    // Round picture buttons: main menu (the wooden ring is "HomeBtnContainer"), map difficulty
    // (MapBeginnerBtn …), difficulty and mode (ModeSelectEasyBtn, DeflationBtn …). Their colours are
    // the picture; darkening its main hue darkened the picture itself (seen 2026-12-05).
    private static readonly string[] s_picture =
    {
        "HomeMonkeysBtn", "HomeInstaPowersBtn", "HomeMonkeyKnowledgeBtn", "LegendsBtn", "AchievementsBtn",
        "StoreBtn", "EventRaceBtn", "EventBtn", "MailBoxBtn", "RogueBoostsBtn", "Map", "ModeSelect",
        "DeflationBtn", "SandboxBtn",
    };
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

        var bare = name.EndsWith("(Clone)", StringComparison.Ordinal) ? name[..^"(Clone)".Length] : name;
        if (ContainsAny(name, s_hide) || EqualsAny(bare, s_hideExact))
        {
            return UiRole.Hide;
        }

        // GreenBtnLong, SettingsBtn, FastForwardBtn, HomeBtnContainer … and the mod's own copies
        // ("… (ZoomIN)"), so a copy keeps its role. "GlowBtnCircle" is a glow.
        if (ContainsAny(name, s_button)
            || (name.Contains("Btn", StringComparison.Ordinal) && !name.Contains("Glow", StringComparison.OrdinalIgnoreCase)))
        {
            return ContainsAny(name, s_picture) ? UiRole.Keep : UiRole.Button;
        }

        // DartMonkeyIcon(Clone), EngineerMonkeyicon, CoinIcon, Sheriff1Portrait; not "IconBg" and the like.
        if (bare.EndsWith("Icon", StringComparison.OrdinalIgnoreCase) || bare.EndsWith("Portrait", StringComparison.OrdinalIgnoreCase))
        {
            return UiRole.Icon;
        }

        return !ContainsAny(name, s_keep) && ContainsAny(name, s_panel) ? UiRole.Panel : UiRole.Keep;
    }

    private static bool EqualsAny(string name, string[] names)
    {
        foreach (var candidate in names)
        {
            if (name.Equals(candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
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
