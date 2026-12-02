using static ZoomIN.Rendering.Tests.Gpu.SmartInvertRender;

namespace ZoomIN.Rendering.Tests.Gpu;

/// <summary>Light buttons and icons on a dark bar (Teams meeting toolbar) stay original in the smart inversion.</summary>
public sealed class SmartInvertIconTests
{
    // A dark bar with a white button; a dark glyph (a 6 px ring) sits in its middle.
    private static Bgra Button(int x, int y, int left, int top, int width, int height)
    {
        var inside = x >= left && x < left + width && y >= top && y < top + height;
        if (!inside)
        {
            return Bar;
        }

        var dx = x - (left + (width / 2));
        var dy = y - (top + (height / 2));
        var radius = Math.Sqrt((dx * dx) + (dy * dy));
        return radius is >= 3 and < 6 ? Black : White;
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(32, 32)]
    [InlineData(48, 24)]
    public void WhiteButtonOnDarkBar_StaysWhite(int width, int height)
    {
        var left = (Size - width) / 2;
        var top = (Size - height) / 2;
        var pixels = Render((x, y) => Button(x, y, left, top, width, height), SmartMonitor);

        // Sample the button corners and edge middles: not the glyph, not the 1 px border.
        var samples = new[]
        {
            (left + 3, top + 3), (left + width - 4, top + 3), (left + 3, top + height - 4),
            (left + width - 4, top + height - 4), (left + (width / 2), top + 3),
        };
        foreach (var (x, y) in samples)
        {
            Assert.True(Luma(pixels.At(x, y)) > 220, $"{width}x{height} button at ({x},{y}) must stay white, got {Luma(pixels.At(x, y))}");
        }

        Assert.True(Luma(pixels.At(4, 4)) < 60, "the bar stays dark");
    }

    [Fact]
    public void WhiteGlyphStrokes_OnDarkBar_StayWhite()
    {
        // A "+" made of 3 px white strokes on the bar.
        static Bgra Image(int x, int y) => (Math.Abs(x - 64) <= 1 && Math.Abs(y - 64) <= 12) || (Math.Abs(y - 64) <= 1 && Math.Abs(x - 64) <= 12) ? White : Bar;

        var pixels = Render(Image, SmartMonitor);

        Assert.True(Luma(pixels.At(64, 54)) > 220, $"stroke must stay white, got {Luma(pixels.At(64, 54))}");
        Assert.True(Luma(pixels.At(56, 64)) > 220, $"stroke must stay white, got {Luma(pixels.At(56, 64))}");
        Assert.True(Luma(pixels.At(30, 30)) < 60, "the bar stays dark");
    }
}
