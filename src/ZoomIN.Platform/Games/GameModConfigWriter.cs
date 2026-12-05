using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ZoomIN.Core.Diagnostics;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// Writes &lt;game&gt;\UserData\ZoomIN\&lt;config&gt;.json, which the mod polls about once a second
/// (<see cref="GameModConfig"/>). Atomic, so the mod never reads half a file.
/// </summary>
public sealed class GameModConfigWriter : IGameModConfigWriter
{
    private readonly ILogger _log;

    public GameModConfigWriter(ILogger<GameModConfigWriter> log)
    {
        _log = log;
    }

    public bool Write(GameInfo game, string folder, GameAdaptationOptions options)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(folder);
        using var activity = Telemetry.Source.StartActivity("zoomin.games.config")?.SetTag("zoomin.game", game.Id);
        var config = GameModConfig.From(options);
        try
        {
            new ModFileOperations(folder).WriteAtomically(ModFolderLayout.ConfigFile(game), JsonSerializer.Serialize(config, GamesJsonContext.Default.GameModConfig));
            activity?.SetTag("zoomin.games.enabled", config.Enabled)?.SetTag("zoomin.games.cursor_scale", config.CursorScale);
            _log.ConfigWritten(game.Id, config.Enabled, config.MapDarkness, config.CursorScale);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.ConfigNotWritten(game.Id, ex.GetType().Name);
            activity?.SetStatus(ActivityStatusCode.Error, ex.GetType().Name);
            return false;
        }
    }
}
