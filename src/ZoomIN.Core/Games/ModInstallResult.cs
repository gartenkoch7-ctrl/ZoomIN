namespace ZoomIN.Core.Games;

/// <summary>Outcome of installing or removing a game adaptation.</summary>
public enum ModInstallResult
{
    Ok,

    /// <summary>The game is running; its files are in use.</summary>
    GameRunning,

    /// <summary>Our mod file is missing next to ZoomIN.exe (GameMods\).</summary>
    ModFileMissing,

    /// <summary>MelonLoader could not be downloaded.</summary>
    DownloadFailed,

    /// <summary>The download's SHA-256 is not the pinned one; nothing was extracted.</summary>
    ChecksumMismatch,

    /// <summary>No write access to the game folder (e.g. below Program Files).</summary>
    AccessDenied,

    /// <summary>Another error (also: whether the game runs could not be checked); what was written so far was removed again.</summary>
    Failed,

    /// <summary>Another install or removal for this game is still running.</summary>
    Busy,

    /// <summary>Installed, but the live config for the mod could not be written.</summary>
    ConfigNotWritten,
}
