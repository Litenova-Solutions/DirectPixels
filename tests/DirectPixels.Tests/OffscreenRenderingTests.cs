using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using DirectPixels.Raster.Abstractions;
using DirectPixels.Wayland;
using Xunit;

namespace DirectPixels.Tests;

public sealed class OffscreenRenderingTests
{
    [Fact]
    public void ClearAndFillRect_BlendsOpaqueAndSemiTransparentPixelsExactly()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(64, 32, dpiScale: 1.5f);
        Assert.Equal("Offscreen (SIMD)", window.BackendName);
        Assert.Equal(new PixelSize(64, 32), window.Metrics.PhysicalSize);
        Assert.Equal(1.5f, window.Metrics.DpiScale);

        window.PrepareFrame();
        window.Canvas.Clear(new PixelColor(10, 20, 30));
        window.Canvas.FillRect(4, 4, 20, 10, new PixelColor(200, 100, 50, 255));
        window.Canvas.FillRect(10, 6, 12, 6, new PixelColor(0, 255, 0, 128));
        window.Present();

        byte[] rgb = new byte[64 * 32 * 3];
        window.Canvas.CopyRgb24To(rgb);

        AssertPixel(rgb, 64, 0, 0, 10, 20, 30);
        AssertPixel(rgb, 64, 5, 5, 200, 100, 50);

        // Exact integer straight-alpha blend of (0, 255, 0, 128) over (200, 100, 50):
        // invA = 127: R = (200*127)/255 = 99, G = (255*128 + 100*127)/255 = 177, B = (50*127)/255 = 24.
        AssertPixel(rgb, 64, 12, 8, 99, 177, 24);
    }

    [Fact]
    public void PushClip_IntersectsNestedClipsAndRestoresPreviousState()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(32, 32);
        window.Canvas.Clear(PixelColor.Black);

        using (window.Canvas.PushClip(new PixelRect(4, 4, 16, 16)))
        {
            Assert.Equal(new PixelRect(4, 4, 16, 16), window.Canvas.ClipRect);
            using (window.Canvas.PushClip(new PixelRect(10, 10, 16, 16)))
            {
                Assert.Equal(new PixelRect(10, 10, 10, 10), window.Canvas.ClipRect);
                window.Canvas.FillRect(0, 0, 32, 32, PixelColor.White);
            }

            Assert.Equal(new PixelRect(4, 4, 16, 16), window.Canvas.ClipRect);
        }

        Assert.Null(window.Canvas.ClipRect);

        byte[] rgb = new byte[32 * 32 * 3];
        window.Canvas.CopyRgb24To(rgb);
        AssertPixel(rgb, 32, 9, 9, 0, 0, 0);
        AssertPixel(rgb, 32, 10, 10, 255, 255, 255);
        AssertPixel(rgb, 32, 19, 19, 255, 255, 255);
        AssertPixel(rgb, 32, 20, 20, 0, 0, 0);
    }

    [Fact]
    public void BlitImageAndTintedMask_SupportsOneToOneScalingAndMirroring()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(32, 32);
        window.Canvas.Clear(PixelColor.Black);

        PixelImageId image = window.Canvas.Images.Create(2, 2);
        Assert.True(image.IsValid);

        // 2x2 RGBA: (Red, Green / Blue, White)
        byte[] rgba =
        [
            255, 0, 0, 255,   0, 255, 0, 255,
            0, 0, 255, 255,   255, 255, 255, 255,
        ];
        window.Canvas.Images.Update(image, new PixelRect(0, 0, 2, 2), rgba, strideBytes: 8);

        // 1:1 image blit at (2, 2).
        window.Canvas.BlitImage(image, new PixelRect(0, 0, 2, 2), new PixelRect(2, 2, 2, 2));

        // Horizontally flipped tinted mask at (10, 2): white pixel at (1,1) flips to x=10, y=3.
        window.Canvas.BlitTintedMask(
            image,
            new PixelRect(0, 0, 2, 2),
            new PixelRect(10, 2, 2, 2),
            new PixelColor(120, 140, 160, 255),
            flipX: true,
            flipY: false);

        // Scaled bilinear blit (2x2 -> 8x8) at (2, 10).
        window.Canvas.BlitImage(image, new PixelRect(0, 0, 2, 2), new PixelRect(2, 10, 8, 8));

        byte[] rgb = new byte[32 * 32 * 3];
        window.Canvas.CopyRgb24To(rgb);

        AssertPixel(rgb, 32, 2, 2, 255, 0, 0);
        AssertPixel(rgb, 32, 3, 2, 0, 255, 0);
        AssertPixel(rgb, 32, 2, 3, 0, 0, 255);
        AssertPixel(rgb, 32, 3, 3, 255, 255, 255);
        AssertPixel(rgb, 32, 10, 3, 120, 140, 160);

        window.Canvas.Images.Destroy(image);
        PixelImageId reused = window.Canvas.Images.Create(1, 1);
        Assert.Equal(image, reused);
    }

    [Fact]
    public void BlitBgraPixels_CopiesAndBlendsCallerOwnedSpansWithClipping()
    {
        using IWindow window = OffscreenWindowFactory.CreateSurface(16, 16);
        window.Canvas.Clear(new PixelColor(100, 100, 100));

        uint opaqueCyan = new PixelColor(0, 200, 250, 255).ToBgra32();
        uint halfRed = new PixelColor(255, 0, 0, 128).ToBgra32();
        uint[] buffer = [opaqueCyan, opaqueCyan, halfRed, halfRed];

        window.Canvas.BlitBgraPixels(buffer, stridePixels: 2, new PixelRect(2, 2, 2, 2), blendAlpha: false);
        window.Canvas.BlitBgraPixels(buffer, stridePixels: 2, new PixelRect(6, 2, 2, 2), blendAlpha: true);

        byte[] rgb = new byte[16 * 16 * 3];
        window.Canvas.CopyRgb24To(rgb);

        AssertPixel(rgb, 16, 2, 2, 0, 200, 250);
        AssertPixel(rgb, 16, 2, 3, 255, 0, 0);
        AssertPixel(rgb, 16, 6, 3, 177, 49, 49);
    }

    [Fact]
    public void RasterCanvas_TracksAndConsumesMinimalDamageBounds()
    {
        using IRasterCanvas canvas = RasterCanvasFactory.Create();
        uint[] backing = new uint[40 * 40];
        canvas.BindManagedBuffer(backing, 40, 40);

        Assert.Equal(new PixelRect(0, 0, 40, 40), canvas.ConsumeDamageRect());
        Assert.Equal(PixelRect.Empty, canvas.ConsumeDamageRect());

        canvas.FillRect(4, 6, 8, 10, PixelColor.White);
        canvas.FillRect(20, 12, 5, 12, PixelColor.White);

        Assert.Equal(new PixelRect(4, 6, 21, 18), canvas.ConsumeDamageRect());
        Assert.Equal(PixelRect.Empty, canvas.ConsumeDamageRect());
    }

    [Fact]
    public async Task WindowChromeClipboardAndCrossThreadWake_BehaveDeterministically()
    {
        IWindowFactory factory = OffscreenWindowFactory.CreateDefault();
        using IWindow window = factory.CreateWindow(new WindowOptions
        {
            Title = "Test Window",
            AppId = "directpixels.tests",
            LogicalWidth = 320,
            LogicalHeight = 240,
        });

        Assert.Null(window.Clipboard.TryGetText());
        window.Clipboard.SetText("https://example.com/archive.tar.zst");
        Assert.Equal("https://example.com/archive.tar.zst", window.Clipboard.TryGetText());

        window.Chrome.ToggleMaximize();
        Assert.True(window.Metrics.IsMaximized);
        Assert.True(window.Events.TryPoll(out WindowEvent? maxEvent));
        WindowEvent.StateChanged stateChanged = Assert.IsType<WindowEvent.StateChanged>(maxEvent);
        Assert.Equal(WindowState.Maximized, stateChanged.State);

        window.Chrome.RequestActivation();
        Assert.True(window.Events.TryPoll(out WindowEvent? focusEvent));
        WindowEvent.FocusChanged focusChanged = Assert.IsType<WindowEvent.FocusChanged>(focusEvent);
        Assert.True(focusChanged.IsFocused);

        Task wakeTask = Task.Run(async () =>
        {
            await Task.Delay(25);
            window.Events.Wake();
        });

        bool woke = window.Events.Wait(timeoutMilliseconds: 1000, out WindowEvent? wakeEvent);
        await wakeTask;

        Assert.True(woke);
        Assert.IsType<WindowEvent.Wakeup>(wakeEvent);
    }

    [Fact]
    public void WaylandWindowFactory_ValidatesArgumentsAndReportsBackendName()
    {
        IWindowFactory factory = WaylandWindowFactory.CreateDefault();
        Assert.Equal("Linux (Wayland SHM)", factory.BackendName);
        Assert.Throws<ArgumentNullException>(() => factory.CreateWindow(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => factory.CreateWindow(new WindowOptions
        {
            Title = "Invalid",
            AppId = "directpixels.invalid",
            LogicalWidth = 0,
            LogicalHeight = 100,
        }));
    }

    private static void AssertPixel(byte[] rgb, int width, int x, int y, byte expectedR, byte expectedG, byte expectedB)
    {
        int offset = ((y * width) + x) * 3;
        Assert.Equal(expectedR, rgb[offset]);
        Assert.Equal(expectedG, rgb[offset + 1]);
        Assert.Equal(expectedB, rgb[offset + 2]);
    }
}
