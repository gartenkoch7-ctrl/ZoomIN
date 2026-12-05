using Microsoft.Extensions.Logging;
using ZoomIN.Core.Games;

namespace ZoomIN.App.Games;

/// <summary>Log messages of the page "Spiele" and the start check (event ids 1800–1819); only game ids and results.</summary>
internal static partial class AppGamesLog
{
    [LoggerMessage(EventId = 1800, Level = LogLevel.Information, Message = "Game {Game}: install declined in the warning dialog")]
    public static partial void InstallDeclined(this ILogger logger, string game);

    [LoggerMessage(EventId = 1801, Level = LogLevel.Information, Message = "Game {Game}: adaptation switched on: {Enabled}")]
    public static partial void Switched(this ILogger logger, string game, bool enabled);

    [LoggerMessage(EventId = 1802, Level = LogLevel.Information, Message = "Game {Game}: {Operation} from the settings page: {Result}")]
    public static partial void Finished(this ILogger logger, string game, string operation, ModInstallResult result);

    [LoggerMessage(EventId = 1803, Level = LogLevel.Error, Message = "Game {Game}: {Operation} from the settings page failed")]
    public static partial void ActionFailed(this ILogger logger, Exception exception, string game, string operation);

    [LoggerMessage(EventId = 1804, Level = LogLevel.Error, Message = "The settings page for games could not be opened")]
    public static partial void PageFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1805, Level = LogLevel.Information, Message = "Game {Game}: adaptation installed at start: {Installed}")]
    public static partial void InstallChecked(this ILogger logger, string game, bool installed);

    [LoggerMessage(EventId = 1806, Level = LogLevel.Warning, Message = "Game {Game}: install state not checked at start: {Reason}")]
    public static partial void InstallCheckFailed(this ILogger logger, string game, string reason);

    [LoggerMessage(EventId = 1807, Level = LogLevel.Information, Message = "Game {Game}: pointer size in the game set to {Scale}")]
    public static partial void CursorScaleChanged(this ILogger logger, string game, double scale);
}
