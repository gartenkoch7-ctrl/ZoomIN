using ZoomIN.Core.Games;

namespace ZoomIN.Core.Tests.Games;

/// <summary>ADR-0034 decision 3: only a game whose adaptation is installed and on goes without ZoomIN's filter.</summary>
public sealed class GameAdaptedProcessesTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void AdaptedProcesses_NeedInstalledAndEnabled(bool installed, bool enabled, bool adapted)
    {
        var games = GameOptions.Default.With(GameCatalog.Btd6, new GameAdaptationOptions { Installed = installed, Enabled = enabled });

        Assert.Equal(adapted, games.For(GameCatalog.Btd6).IsActive);
        Assert.Equal(adapted, games.AdaptedProcesses().Contains("bloonstd6.exe"));
    }

    [Fact]
    public void Factory_IsNotInstalled_SoNoGameIsAdapted()
    {
        Assert.False(GameOptions.Default.Btd6.Installed);
        Assert.Empty(GameOptions.Default.AdaptedProcesses());
    }
}
