using ZoomIN.Core.Games;
using ZoomIN.Core.Viewport;
using ZoomIN.Core.WindowFilters;

namespace ZoomIN.Core.Tests.WindowFilters;

/// <summary>
/// An adapted game keeps its own colours also while the filter per window is off (ADR-0034,
/// decision 3): the monitor filter must not lie on top of the game's own dark mode.
/// </summary>
public sealed class AdaptedGameFilterOffTests
{
    private static readonly WindowKind s_btd6 = new("BloonsTD6.exe", "UnityWndClass");
    private static readonly WindowKind s_word = new("winword.exe", "OpusApp");

    private static WindowFilterOptions Off { get; } = WindowFilterOptions.Default with { Enabled = false };

    private static WindowFilterOptions AdaptedOff { get; } = Off with
    {
        AdaptedGames = GameOptions.Default.With(GameCatalog.Btd6, new GameAdaptationOptions { Installed = true }).AdaptedProcesses(),
    };

    [Theory]
    [InlineData(WindowBrightness.Light)]
    [InlineData(WindowBrightness.Dark)]
    [InlineData(WindowBrightness.Pending)]
    public void AdaptedGame_WithFilterOff_KeepsItsColours(WindowBrightness brightness)
    {
        Assert.Equal(WindowPalette.Original, WindowFilterResolver.Resolve(s_btd6, WindowRole.Normal, brightness, AdaptedOff));
    }

    [Fact]
    public void AdaptedGame_WithFilterOff_IgnoresUserRules_AndIsNotMeasured()
    {
        // Rules belong to the filter per window and rest with it; the game still stays unfiltered.
        var options = AdaptedOff.WithRule(WindowFilterRule.For(s_btd6, WindowFilterChoice.Automatic));

        Assert.Equal(WindowPalette.Original, WindowFilterResolver.Resolve(s_btd6, WindowRole.Normal, WindowBrightness.Light, options));
        Assert.False(WindowFilterResolver.NeedsMeasurement(s_btd6, WindowRole.Normal, options));
    }

    [Fact]
    public void OtherWindows_WithFilterOff_StayOnTheMonitorFilter()
    {
        Assert.Equal(WindowPalette.Monitor, WindowFilterResolver.Resolve(s_word, WindowRole.Normal, WindowBrightness.Light, AdaptedOff));
        Assert.Equal(WindowPalette.Monitor, WindowFilterResolver.Resolve(s_btd6, WindowRole.Shell, WindowBrightness.Light, AdaptedOff));
    }

    [Fact]
    public void GameWithoutActiveAdaptation_WithFilterOff_StaysOnTheMonitorFilter()
    {
        Assert.Equal(WindowPalette.Monitor, WindowFilterResolver.Resolve(s_btd6, WindowRole.Normal, WindowBrightness.Dark, Off));
    }

    [Fact]
    public void ProgramOutsideTheCatalog_IsNoAdaptedGame_EvenIfListed()
    {
        var options = Off with { AdaptedGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "winword.exe" } };

        Assert.Equal(WindowPalette.Monitor, WindowFilterResolver.Resolve(s_word, WindowRole.Normal, WindowBrightness.Light, options));
    }

    [Fact]
    public void TracksWindows_WhileOnOrWhileAGameIsAdapted()
    {
        Assert.True(WindowFilterOptions.Default.TracksWindows);
        Assert.False(Off.TracksWindows);
        Assert.True(AdaptedOff.TracksWindows);
    }

    [Fact]
    public void Layout_WithFilterOff_GivesTheGameAndItsPopupOwnRegions_AndCoversItWithWindowsAbove()
    {
        var game = new TrackedWindow(1, new PhysicalRect(0, 0, 1920, 1080), s_btd6, WindowRole.Normal, WindowBrightness.Pending, 0, 10);
        var menu = new TrackedWindow(2, new PhysicalRect(100, 100, 200, 300), s_btd6, WindowRole.Popup, WindowBrightness.Pending, 1, 10);
        var word = new TrackedWindow(3, new PhysicalRect(500, 500, 800, 400), s_word, WindowRole.Normal, WindowBrightness.Light, 0, 20);

        var regions = WindowLayout.Build([word, menu, game], AdaptedOff);

        Assert.Equal([word.Bounds, menu.Bounds, game.Bounds], regions.Rects.ToArray());
        Assert.Equal([WindowPalette.Monitor, WindowPalette.Original, WindowPalette.Original], regions.Palette.ToArray());
    }

    [Fact]
    public void Layout_WithFilterOff_AndNoAdaptedGame_GivesNoRegions()
    {
        var game = new TrackedWindow(1, new PhysicalRect(0, 0, 1920, 1080), s_btd6, WindowRole.Normal, WindowBrightness.Light, 0, 10);

        Assert.Same(WindowRegions.Empty, WindowLayout.Build([game], Off));
    }
}
