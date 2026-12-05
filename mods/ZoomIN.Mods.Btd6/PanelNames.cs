using System;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Which UI sprites are panel backgrounds, by name (seen in the spike: MainBGPanelBlueNotches,
/// SmallFrameThin, BrownInsertPanel, InsertPanelWhiteRound, SmallSquareWhite …). Buttons, icons
/// and effects are never panels, even if their name also says "Panel".
/// </summary>
internal static class PanelNames
{
    private static readonly string[] s_panel = { "Panel", "Insert", "BG", "Frame", "SmallSquareWhite", "Window", "Container" };
    private static readonly string[] s_keep = { "Btn", "Button", "Icon", "Pip", "Glow", "Ray", "Star", "Medal", "Tower", "Sparkle" };

    public static bool IsPanel(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        foreach (var keep in s_keep)
        {
            if (name.Contains(keep, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        foreach (var panel in s_panel)
        {
            if (name.Contains(panel, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
