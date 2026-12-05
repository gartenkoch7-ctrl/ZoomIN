using ZoomIN.Core.Games;
using ZoomIN.Core.Settings;

namespace ZoomIN.Core.Tests.Games;

public sealed class GameOptionsTests
{
    [Fact]
    public void Defaults_AreOn_WithTheSpikeDarkness()
    {
        var options = new AppSettings().Games.For(GameCatalog.Btd6);

        Assert.True(options.Enabled);
        Assert.Equal(0.42, options.MapDarkness);
    }

    [Fact]
    public void With_StoresPerGame()
    {
        var games = GameOptions.Default.With(GameCatalog.Btd6, new GameAdaptationOptions { Enabled = false, MapDarkness = 0.6 });

        Assert.False(games.For(GameCatalog.Btd6).Enabled);
        Assert.Equal(0.6, games.Btd6.MapDarkness);
        Assert.True(GameOptions.Default.Btd6.Enabled);
    }

    [Fact]
    public void UnknownGame_GetsTheDefaults_AndIsNotStored()
    {
        var other = GameCatalog.Btd6 with { Id = "other" };

        Assert.Equal(GameAdaptationOptions.Default, GameOptions.Default.For(other));
        Assert.Equal(GameOptions.Default, GameOptions.Default.With(other, new GameAdaptationOptions { Enabled = false }));
    }

    [Theory]
    [InlineData(double.NaN, 0.42)]
    [InlineData(double.PositiveInfinity, 0.42)]
    [InlineData(-1, 0.15)]
    [InlineData(0.1, 0.15)]
    [InlineData(3, 1)]
    [InlineData(0.5, 0.5)]
    public void Normalized_PutsTheBrightnessFactorIntoRange(double darkness, double expected)
    {
        var games = new GameOptions { Btd6 = new GameAdaptationOptions { MapDarkness = darkness } }.Normalized();

        Assert.Equal(expected, games.Btd6.MapDarkness);
    }

    [Fact]
    public void Normalized_ReplacesAMissingEntry()
    {
        Assert.Equal(GameAdaptationOptions.Default, new GameOptions { Btd6 = null! }.Normalized().Btd6);
    }

    [Fact]
    public void Config_CarriesTheSwitchAndDarkness_WithPanelsOutlineAndTrackOn()
    {
        var config = GameModConfig.From(new GameAdaptationOptions { Enabled = false, MapDarkness = 2 });

        Assert.Equal(1, config.Version);
        Assert.False(config.Enabled);
        Assert.Equal(1, config.MapDarkness);
        Assert.True(config.Panels);
        Assert.True(config.Outline);
        Assert.True(config.Track);
        Assert.Equal(1, config.CursorScale);
    }

    [Theory]
    [InlineData(double.NaN, 1)]
    [InlineData(double.NegativeInfinity, 1)]
    [InlineData(0.5, 1)]
    [InlineData(9, 4)]
    [InlineData(2.25, 2.25)]
    public void Normalized_PutsThePointerSizeIntoRange(double scale, double expected)
    {
        var games = new GameOptions { Btd6 = new GameAdaptationOptions { CursorScale = scale } }.Normalized();

        Assert.Equal(expected, games.Btd6.CursorScale);
        Assert.Equal(expected, GameModConfig.From(new GameAdaptationOptions { CursorScale = scale }).CursorScale);
    }

    [Fact]
    public void PointerSize_IsTheGamesOwnFromTheFactory()
    {
        Assert.Equal(1, new AppSettings().Games.Btd6.CursorScale);
    }
}
