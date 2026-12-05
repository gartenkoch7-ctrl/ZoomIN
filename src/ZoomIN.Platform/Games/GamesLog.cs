using Microsoft.Extensions.Logging;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// Log messages of game detection and adaptations (event ids 2980–2999). Only game ids, results,
/// counts and exception types: no paths (they hold the user name) and no file contents.
/// </summary>
internal static partial class GamesLog
{
    [LoggerMessage(EventId = 2980, Level = LogLevel.Information, Message = "Game {Game} found in Steam library {Library} of {Libraries}")]
    public static partial void GameFound(this ILogger logger, string game, int library, int libraries);

    [LoggerMessage(EventId = 2981, Level = LogLevel.Information, Message = "Game {Game} not found: {Reason}")]
    public static partial void GameNotFound(this ILogger logger, string game, string reason);

    [LoggerMessage(EventId = 2982, Level = LogLevel.Information, Message = "Game {Game}: adaptation installed (loader by ZoomIN: {LoaderOwn}, {Files} files)")]
    public static partial void Installed(this ILogger logger, string game, bool loaderOwn, int files);

    [LoggerMessage(EventId = 2983, Level = LogLevel.Warning, Message = "Game {Game}: {Operation} refused: {Result}")]
    public static partial void Refused(this ILogger logger, string game, string operation, ModInstallResult result);

    [LoggerMessage(EventId = 2984, Level = LogLevel.Error, Message = "Game {Game}: install failed ({Reason}); {Files} written files removed again")]
    public static partial void InstallFailed(this ILogger logger, string game, string reason, int files);

    [LoggerMessage(EventId = 2985, Level = LogLevel.Information, Message = "Game {Game}: adaptation removed (loader by ZoomIN: {LoaderOwn}, {Files} files)")]
    public static partial void Removed(this ILogger logger, string game, bool loaderOwn, int files);

    [LoggerMessage(EventId = 2986, Level = LogLevel.Error, Message = "Game {Game}: removal failed ({Reason})")]
    public static partial void RemovalFailed(this ILogger logger, string game, string reason);

    [LoggerMessage(EventId = 2987, Level = LogLevel.Warning, Message = "MelonLoader {Version} rejected: checksum mismatch")]
    public static partial void LoaderChecksumMismatch(this ILogger logger, string version);

    [LoggerMessage(EventId = 2988, Level = LogLevel.Warning, Message = "MelonLoader {Version} not downloaded ({Reason})")]
    public static partial void LoaderNotDownloaded(this ILogger logger, string version, string reason);

    [LoggerMessage(EventId = 2989, Level = LogLevel.Information, Message = "MelonLoader {Version} ready ({Source})")]
    public static partial void LoaderReady(this ILogger logger, string version, string source);

    [LoggerMessage(EventId = 2990, Level = LogLevel.Debug, Message = "Game {Game}: live config written (enabled {Enabled}, map darkness {MapDarkness}, cursor scale {CursorScale})")]
    public static partial void ConfigWritten(this ILogger logger, string game, bool enabled, double mapDarkness, double cursorScale);

    [LoggerMessage(EventId = 2991, Level = LogLevel.Warning, Message = "Game {Game}: live config not written ({Reason})")]
    public static partial void ConfigNotWritten(this ILogger logger, string game, string reason);

    [LoggerMessage(EventId = 2992, Level = LogLevel.Information, Message = "Game {Game}: a mod loader is already there; it stays as it is")]
    public static partial void LoaderPresent(this ILogger logger, string game);

    [LoggerMessage(EventId = 2993, Level = LogLevel.Warning, Message = "Game {Game}: {Count} unsafe or existing loader entries skipped")]
    public static partial void EntriesSkipped(this ILogger logger, string game, int count);

    [LoggerMessage(EventId = 2994, Level = LogLevel.Warning, Message = "Game {Game}: install manifest unreadable ({Reason})")]
    public static partial void ManifestUnreadable(this ILogger logger, string game, string reason);

    [LoggerMessage(EventId = 2995, Level = LogLevel.Warning, Message = "Game {Game}: reading the Steam libraries failed ({Reason})")]
    public static partial void LibrariesUnreadable(this ILogger logger, string game, string reason);
}
