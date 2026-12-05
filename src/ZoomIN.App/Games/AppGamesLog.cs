using Microsoft.Extensions.Logging;
using ZoomIN.Core.Games;

namespace ZoomIN.App.Games;

/// <summary>Log messages of the page "Spiele" (event ids 1800–1819); only game ids and results.</summary>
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
}
