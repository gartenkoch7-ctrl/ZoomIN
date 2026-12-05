using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using ZoomIN.Core.Games;
using ZoomIN.Platform.Games;

namespace ZoomIN.Platform.Tests.Games;

public sealed class GameModConfigWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ZoomIN-GameConfig-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Write_UsesTheContractNames_AndLeavesNoTempFile()
    {
        var writer = new GameModConfigWriter(NullLogger<GameModConfigWriter>.Instance);

        Assert.True(writer.Write(GameCatalog.Btd6, _folder, new GameAdaptationOptions { Enabled = false, MapDarkness = 0.5, CursorScale = 2.5 }));

        var path = Path.Combine(_folder, "UserData", "ZoomIN", "btd6.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var root = json.RootElement;
        Assert.Equal(1, root.GetProperty("Version").GetInt32());
        Assert.False(root.GetProperty("Enabled").GetBoolean());
        Assert.Equal(0.5, root.GetProperty("MapDarkness").GetDouble());
        Assert.True(root.GetProperty("Panels").GetBoolean());
        Assert.True(root.GetProperty("Outline").GetBoolean());
        Assert.True(root.GetProperty("Track").GetBoolean());
        Assert.Equal(2.5, root.GetProperty("CursorScale").GetDouble());
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Write_ReplacesTheOldValues()
    {
        var writer = new GameModConfigWriter(NullLogger<GameModConfigWriter>.Instance);
        writer.Write(GameCatalog.Btd6, _folder, GameAdaptationOptions.Default);

        writer.Write(GameCatalog.Btd6, _folder, GameAdaptationOptions.Default with { Enabled = false });

        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "UserData", "ZoomIN", "btd6.json")));
        Assert.False(json.RootElement.GetProperty("Enabled").GetBoolean());
    }
}
