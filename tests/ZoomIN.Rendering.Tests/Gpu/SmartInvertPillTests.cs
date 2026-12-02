using static ZoomIN.Rendering.Tests.Gpu.SmartInvertRender;

namespace ZoomIN.Rendering.Tests.Gpu;

/// <summary>Pill-shaped, anti-aliased toolbar buttons (Teams meeting bar) with a white glyph.</summary>
public sealed class SmartInvertPillTests
{
    private static Bgra Pill(int x, int y, int width, int height, Bgra fill)
    {
        var rx = Math.Max(Math.Abs(x - 64) - ((width / 2) - (height / 2)), 0);
        var d = Math.Sqrt((rx * rx) + ((y - 64) * (y - 64))) - (height / 2.0);
        if (d > 0.5)
        {
            return Bar;
        }

        if ((Math.Abs(x - 64) <= 1 && Math.Abs(y - 64) <= 7) || (Math.Abs(y - 64) <= 1 && Math.Abs(x - 64) <= 7))
        {
            return White;
        }

        var a = Math.Clamp(0.5 - d, 0, 1);
        return new Bgra((byte)(Bar.B + ((fill.B - Bar.B) * a)), (byte)(Bar.G + ((fill.G - Bar.G) * a)), (byte)(Bar.R + ((fill.R - Bar.R) * a)), 255);
    }

    [Theory]
    [InlineData(28, 28, 255)]
    [InlineData(44, 28, 255)]
    [InlineData(64, 32, 255)]
    [InlineData(44, 28, 200)]
    [InlineData(64, 32, 200)]
    public void LightPill_OnDarkBar_StaysOriginal_AcrossItsWholeSurface(int width, int height, int grey)
    {
        var fill = new Bgra((byte)grey, (byte)grey, (byte)grey, 255);
        var pixels = Render((x, y) => Pill(x, y, width, height, fill), SmartMonitor);

        // Every pixel inside the pill (glyph excluded) keeps its luma: no black, no blotches.
        for (var y = 64 - (height / 2) + 3; y < 64 + (height / 2) - 3; y++)
        {
            for (var x = 64 - (width / 2) + 3; x < 64 + (width / 2) - 3; x++)
            {
                if (Math.Abs(x - 64) <= 9 && Math.Abs(y - 64) <= 9)
                {
                    continue;
                }

                var source = Luma(Pill(x, y, width, height, fill));
                Assert.True(Math.Abs(Luma(pixels.At(x, y)) - source) < 12, $"{width}x{height}/{grey} at ({x},{y}): {Luma(pixels.At(x, y))} instead of {source}");
            }
        }
    }

    [Fact]
    public void PreciseIconsOff_KeepsThePreviousBehaviour()
    {
        var off = SmartMonitor with { PreciseIcons = false };
        var pixels = Render((x, y) => Pill(x, y, 44, 28, White), off);

        Assert.True(Luma(pixels.At(50, 58)) < 60, "without the island rule the white pill is inverted, as before");
    }

    [Fact]
    public void LightStrip_OnDarkBar_IsStillInverted()
    {
        // A wide light text-field-like strip (open to the left and right) is not an island.
        var pixels = Render((x, y) => y is >= 56 and < 72 ? White : Bar, SmartMonitor);

        Assert.True(Luma(pixels.At(64, 64)) < 60, "a strip across the monitor stays inverted");
    }
}
