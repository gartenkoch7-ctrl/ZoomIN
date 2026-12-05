namespace ZoomIN.App.Localization;

/// <summary>English texts of the page "Games" (M20, ADR-0034).</summary>
internal static class TextsEnglishGames
{
    public static IReadOnlyDictionary<string, string> All { get; } = new Dictionary<string, string>
    {
        ["NavGames"] = "Games",
        ["Games.Title"] = "Games",
        ["Games.Intro"] = "ZoomIN brings its own adaptation for these games. It works inside the game and only changes the colours. While a game's adaptation is installed and active, ZoomIN's own colour filter does not act on that game, so nothing acts twice. With the filter per window on, your own window rule for the game comes first.",
        ["Games.Desc.btd6"] = "Map dark with its hue kept and a light band along the track, menus dark with light text. Bloons, towers and projectiles stay colourful, bloons get a light rim.",
        ["Games.Status.NotFound"] = "Game not found",
        ["Games.Status.NotInstalled"] = "Adaptation not installed",
        ["Games.Status.Installed"] = "Adaptation installed",
        ["Games.Status.Off"] = "Adaptation installed, but off",
        ["Games.Install"] = "Install",
        ["Games.Uninstall"] = "Uninstall",
        ["Games.Update"] = "Update",
        ["Games.Active"] = "Active",
        ["Games.Cursor"] = "Pointer size in the game",
        ["Games.Cursor.Desc"] = "From 1.25 × the game shows a large white arrow with a black rim, over buttons and menus too. 1 × keeps the game's own pointer.",
        ["Games.ModMissing"] = "This ZoomIN version does not contain the adaptation for {0}. It is only built on a PC with the game installed.",
        ["Games.Busy.Install"] = "Installing …",
        ["Games.Busy.Uninstall"] = "Removing …",
        ["Games.Done.Install"] = "Installed. The adaptation works from the next start of {0}.",
        ["Games.Done.Uninstall"] = "Removed. The game folder is as it was before.",
        ["Games.Done.Update"] = "Updated. The new adaptation works from the next start of {0}.",
        ["Games.Result.Busy"] = "An install or removal for {0} is already running. Please wait until it is done.",
        ["Games.Result.ConfigNotWritten"] = "The adaptation is installed, but its settings could not be written to the game folder. Please switch \"Active\" off and on again.",
        ["Games.Result.GameRunning"] = "{0} is running. Please close the game and try again.",
        ["Games.Result.ModFileMissing"] = "The adaptation's file is missing in this ZoomIN version.",
        ["Games.Result.DownloadFailed"] = "MelonLoader could not be downloaded. Please check the internet connection and try again.",
        ["Games.Result.ChecksumMismatch"] = "The MelonLoader download did not have the expected checksum and was discarded. Nothing was installed.",
        ["Games.Result.AccessDenied"] = "ZoomIN may not write to the game folder. The game folder stays as it was.",
        ["Games.Result.Failed"] = "That did not work. The game folder stays as it was. The log has the details.",
        ["Games.Result.Uninstall.AccessDenied"] = "ZoomIN may not delete anything in the game folder. The adaptation is still fully or partly installed.",
        ["Games.Result.Uninstall.Failed"] = "Removing did not work. Please try again; the log has the details.",
        ["Games.Result.Unexpected"] = "That did not work. The log has the details.",
        ["Games.Result.SwitchNotWritten"] = "The setting is saved, but it could not be written to the game folder. Please change it once more in a moment.",
        ["Games.PageFailed"] = "The games could not be loaded. The log has the details.",
        ["Games.Warn.Title"] = "Install the adaptation for {0}?",
        ["Games.Warn.Text"] = "Please read these notes before installing:\n\n"
            + "• {0} shows a \"Modified client\" notice at every start.\n\n"
            + "• Ninja Kiwi may flag accounts that use mods. Flagged accounts may lose online features, for example rankings, competitions and co-op.\n\n"
            + "• We recommend using a separate account for the game with the adaptation, or playing signed out.\n\n"
            + "• For this, ZoomIN downloads the mod loader MelonLoader {1} (Apache-2.0 licence) from GitHub and writes files into the game folder.\n\n"
            + "• \"Uninstall\" removes everything again.\n\n"
            + "Do you want to install the adaptation now?",
        ["Games.Warn.Confirm"] = "Install",
        ["Games.Warn.Cancel"] = "Cancel",
    };
}
