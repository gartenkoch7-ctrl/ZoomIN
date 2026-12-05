using ZoomIN.Core.Games;
using ZoomIN.Core.WindowFilters;

namespace ZoomIN.Core.Tests.WindowFilters;

/// <summary>A game whose own adaptation is installed and on (ADR-0034, decision 3) starts without ZoomIN's colour filter.</summary>
public sealed class WindowFilterPresetsGamesTests
{
    private static readonly WindowKind s_btd6 = new("BloonsTD6.exe", "UnityWndClass");

    private static WindowFilterOptions Adapted { get; } = WindowFilterOptions.Default with
    {
        AdaptedGames = GameOptions.Default.With(GameCatalog.Btd6, new GameAdaptationOptions { Installed = true }).AdaptedProcesses(),
    };

    [Theory]
    [InlineData("BloonsTD6.exe")]
    [InlineData("bloonstd6.EXE")]
    public void CatalogGame_WithActiveAdaptation_StartsWithNone(string process)
    {
        Assert.Equal(WindowFilterChoice.None, WindowFilterPresets.ChoiceWithoutRule(new WindowKind(process, "UnityWndClass"), adaptationActive: true));
        Assert.Equal(WindowFilterChoice.None, WindowFilterResolver.ChoiceFor(new WindowKind(process, "UnityWndClass"), WindowRole.Normal, Adapted, out _));
    }

    [Fact]
    public void CatalogGame_WithoutActiveAdaptation_StaysAutomatic()
    {
        Assert.Equal(WindowFilterChoice.Automatic, WindowFilterPresets.ChoiceWithoutRule(s_btd6, adaptationActive: false));
        Assert.Equal(WindowFilterChoice.Automatic, WindowFilterResolver.ChoiceFor(s_btd6, WindowRole.Normal, WindowFilterOptions.Default, out _));
    }

    [Fact]
    public void OtherProgram_IsNotAGame_EvenIfMarked()
    {
        Assert.Equal(WindowFilterChoice.Automatic, WindowFilterPresets.ChoiceWithoutRule(new WindowKind("BloonsTD5.exe", "UnityWndClass"), adaptationActive: true));
    }

    [Fact]
    public void UserRule_WinsOverTheGamePreset()
    {
        var options = Adapted.WithRule(WindowFilterRule.For(s_btd6, WindowFilterChoice.Automatic));

        Assert.Equal(WindowFilterChoice.Automatic, WindowFilterResolver.ChoiceFor(s_btd6, WindowRole.Normal, options, out _));
    }

    [Fact]
    public void AdaptedGames_SurviveNormalizing()
    {
        Assert.Contains("BloonsTD6.exe", Adapted.Normalized().AdaptedGames);
    }
}
