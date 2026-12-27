using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using Xunit;

namespace DirectPixels.Tests;

public sealed class SimdCompositorEdgeCaseTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(31)]
    [InlineData(33)]
    public void FillRect_OpaqueAndSemiTransparent_HandlesAllSimdAndScalarTailWidths(int rectWidth)
    {
        const int canvasW = 48;
        const int canvasH = 8;
        using IWindow window = OffscreenWindowFactory.CreateSurface(canvasW, canvasH);

        window.PrepareFrame();
        window.Canvas.Clear(new PixelColor(20, 40, 60));
        window.Canvas.FillRect(5, 1, rectWidth, 2, new PixelColor(200, 100, 40, 255));
        window.Canvas.FillRect(5, 4, rectWidth, 2, new PixelColor(100, 200, 240, 128));
        window.Present();

        byte[] rgb = new byte[canvasW * canvasH * 3];
        window.Canvas.CopyRgb24To(rgb);

        for (int x = 0; x < canvasW; x++)
        {
            bool inside = x >= 5 && x < 5 + rectWidth;
            if (inside)
            {
                AssertPixel(rgb, canvasW, x, 1, 200, 100, 40);
                // Blend (100, 200, 240, 128) over (20, 40, 60):
                // R=(100*128+20*127)/255=60, G=(200*128+40*127)/255=120, B=(240*128+60*127)/255=150.
                AssertPixel(rgb, canvasW, x, 4, 60, 120, 150);
            }
            else
            {
                AssertPixel(rgb, canvasW, x, 1, 20, 40, 60);
                AssertPixel(rgb, canvasW, x, 4, 20, 40, 60);
            }
        }
    }

    [Fact]
    public void FillRect_OutOfBoundsNegativeZeroAndTransparent_ClipCleanlyWithoutOverflow()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(16, 16);
        window.Canvas.Clear(new PixelColor(10, 20, 30));

        // Partially outside left/top and right/bottom edges.
        window.Canvas.FillRect(-4, -4, 8, 8, new PixelColor(255, 0, 0));
        window.Canvas.FillRect(12, 12, 10, 10, new PixelColor(0, 255, 0));

        // Fully outside, non-positive, and alpha=0 no-ops.
        window.Canvas.FillRect(-20, -20, 5, 5, PixelColor.White);
        window.Canvas.FillRect(4, 4, 0, 10, PixelColor.White);
        window.Canvas.FillRect(4, 4, 10, -2, PixelColor.White);
        window.Canvas.FillRect(4, 4, 8, 8, new PixelColor(255, 255, 255, 0));

        byte[] rgb = new byte[16 * 16 * 3];
        window.Canvas.CopyRgb24To(rgb);

        AssertPixel(rgb, 16, 0, 0, 255, 0, 0);
        AssertPixel(rgb, 16, 3, 3, 255, 0, 0);
        AssertPixel(rgb, 16, 4, 4, 10, 20, 30);
        AssertPixel(rgb, 16, 12, 12, 0, 255, 0);
        AssertPixel(rgb, 16, 15, 15, 0, 255, 0);
    }

    [Fact]
    public void BlitTintedMask_SupportsAllFourMirrorOrientationsAndIgnoresInvalidImageIds()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(16, 16);
        window.Canvas.Clear(PixelColor.Black);

        PixelImageId mask = window.Canvas.Images.Create(2, 2);
        // Single opaque pixel at top-left (0, 0); remaining three pixels transparent.
        byte[] rgba =
        [
            255, 255, 255, 255,   0, 0, 0, 0,
            0, 0, 0, 0,           0, 0, 0, 0,
        ];
        window.Canvas.Images.Update(mask, new PixelRect(0, 0, 2, 2), rgba, strideBytes: 8);

        PixelColor tint = new(239, 167, 58, 255);
        PixelRect src = new(0, 0, 2, 2);
        window.Canvas.BlitTintedMask(mask, src, new PixelRect(0, 0, 2, 2), tint, flipX: false, flipY: false);
        window.Canvas.BlitTintedMask(mask, src, new PixelRect(4, 0, 2, 2), tint, flipX: true, flipY: false);
        window.Canvas.BlitTintedMask(mask, src, new PixelRect(8, 0, 2, 2), tint, flipX: false, flipY: true);
        window.Canvas.BlitTintedMask(mask, src, new PixelRect(12, 0, 2, 2), tint, flipX: true, flipY: true);

        // Destroyed and default handles must be ignored safely.
        window.Canvas.Images.Destroy(mask);
        window.Canvas.BlitImage(mask, src, new PixelRect(0, 4, 2, 2));
        window.Canvas.BlitTintedMask(default, src, new PixelRect(0, 4, 2, 2), tint);

        byte[] rgb = new byte[16 * 16 * 3];
        window.Canvas.CopyRgb24To(rgb);

        AssertPixel(rgb, 16, 0, 0, 239, 167, 58);
        AssertPixel(rgb, 16, 5, 0, 239, 167, 58);
        AssertPixel(rgb, 16, 8, 1, 239, 167, 58);
        AssertPixel(rgb, 16, 13, 1, 239, 167, 58);
        AssertPixel(rgb, 16, 0, 4, 0, 0, 0);
    }

    [Fact]
    public void CopyRgb24To_ThrowsWhenDestinationBufferIsTooSmall()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(8, 8);
        byte[] tooSmall = new byte[(8 * 8 * 3) - 1];
        Assert.Throws<ArgumentException>(() => window.Canvas.CopyRgb24To(tooSmall));
    }

    private static void AssertPixel(byte[] rgb, int width, int x, int y, byte expectedR, byte expectedG, byte expectedB)
    {
        int offset = ((y * width) + x) * 3;
        Assert.Equal(expectedR, rgb[offset]);
        Assert.Equal(expectedG, rgb[offset + 1]);
        Assert.Equal(expectedB, rgb[offset + 2]);
    }
}
