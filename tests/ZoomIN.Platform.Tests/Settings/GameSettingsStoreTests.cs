using Microsoft.Extensions.Logging.Abstractions;
using ZoomIN.Core.Games;
using ZoomIN.Core.Settings;
using ZoomIN.Core.WindowFilters;
using ZoomIN.Platform.Settings;

namespace ZoomIN.Platform.Tests.Settings;

/// <summary>Game adaptations (M20) in settings.json: round trip, and defaults for older or hand-edited files.</summary>
public sealed class GameSettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("ZoomIN-GameSettings-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string SettingsPath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void SaveThenLoad_KeepsTheGameOptions()
    {
        var store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, SettingsPath);
        var games = GameOptions.Default.With(GameCatalog.Btd6, new GameAdaptationOptions { Enabled = false, MapDarkness = 0.6, Installed = true });

        store.Save(new AppSettings { Games = games, WindowFilter = WindowFilterOptions.Default with { AdaptedGames = games.AdaptedProcesses() } });

        Assert.Equal(games, store.Load().Games);

        // Only the stored flags; the derived values stay out of the file.
        var text = File.ReadAllText(SettingsPath);
        Assert.DoesNotContain("IsActive", text, StringComparison.Ordinal);
        Assert.DoesNotContain("AdaptedGames", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "LastZoomLevel": 2 }""")]
    [InlineData("""{ "Games": null }""")]
    [InlineData("""{ "Games": { "Btd6": null } }""")]
    public void OlderOrHandEditedFile_GetsTheDefaults(string json)
    {
        File.WriteAllText(SettingsPath, json);

        var loaded = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, SettingsPath).Load();

        Assert.Equal(GameOptions.Default, loaded.Games);
        Assert.True(loaded.Games.For(GameCatalog.Btd6).Enabled);
    }

    [Fact]
    public void OutOfRangeDarkness_IsPutBackIntoRange()
    {
        File.WriteAllText(SettingsPath, """{ "Games": { "Btd6": { "Enabled": true, "MapDarkness": 7 } } }""");

        var loaded = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, SettingsPath).Load();

        Assert.Equal(1, loaded.Games.Btd6.MapDarkness);
    }
}
