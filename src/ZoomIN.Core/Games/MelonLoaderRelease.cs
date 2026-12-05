namespace ZoomIN.Core.Games;

/// <summary>
/// The pinned MelonLoader build ZoomIN installs (ADR-0034, Apache-2.0). Downloaded at install time,
/// never shipped; rejected unless its SHA-256 matches.
/// </summary>
public static class MelonLoaderRelease
{
    public const string Version = "0.7.2";

    public static Uri Download { get; } = new("https://github.com/LavaGang/MelonLoader/releases/download/v0.7.2/MelonLoader.x64.zip");

    /// <summary>Lower-case hex.</summary>
    public const string Sha256 = "5cedb66dc5595de19fd4dd6b4c178440da293c6d7f511e14bdf0fea407c9a1f7";

    /// <summary>File name of the cached download in ZoomIN's own folder.</summary>
    public const string CacheFileName = "MelonLoader.x64-0.7.2.zip";
}
