using BenchmarkDotNet.Attributes;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;

namespace DirectPixels.Benchmarks;

/// <summary>
///     Microbenchmarks measuring DirectPixels.Raster SIMD 2D composition throughput and per-frame allocations at 1080p.
/// </summary>
[MemoryDiagnoser]
public class RasterCanvasBenchmarks
{
    private const int FrameWidth = 1920;
    private const int FrameHeight = 1080;

    private IWindow _window = null!;
    private PixelImageId _glyphAtlas;
    private PixelImageId _sourcePhoto;
    private PixelRect[] _glyphSrcRects = null!;
    private PixelRect[] _glyphDstRects = null!;
    private PixelColor _backdrop;
    private PixelColor _panelColor;
    private PixelColor _accentColor;
    private PixelColor _alphaOverlay;
    private PixelColor _textTint;
    private PixelRect _fullFrameRect;
    private PixelRect _photoSrcRect;

    [GlobalSetup]
    public void Setup()
    {
        _window = OffscreenWindowFactory.CreateSurface(FrameWidth, FrameHeight);
        _backdrop = new PixelColor(8, 17, 33, 255);
        _panelColor = new PixelColor(13, 24, 44, 255);
        _accentColor = new PixelColor(239, 167, 58, 255);
        _alphaOverlay = new PixelColor(239, 167, 58, 128);
        _textTint = new PixelColor(246, 247, 250, 255);
        _fullFrameRect = new PixelRect(0, 0, FrameWidth, FrameHeight);

        // Seeded 512x512 RGBA alpha-mask atlas simulating FreeType glyph bitmaps.
        Random rng = new(42);
        byte[] atlasBytes = new byte[512 * 512 * 4];
        for (int i = 0; i < atlasBytes.Length; i += 4)
        {
            atlasBytes[i] = 255;
            atlasBytes[i + 1] = 255;
            atlasBytes[i + 2] = 255;
            atlasBytes[i + 3] = (byte)rng.Next(0, 256);
        }

        _glyphAtlas = _window.Canvas.Images.Create(512, 512);
        _window.Canvas.Images.Update(_glyphAtlas, new PixelRect(0, 0, 512, 512), atlasBytes, 512 * 4);

        // Seeded 1280x720 RGBA image for bilinear scaling tests.
        _photoSrcRect = new PixelRect(0, 0, 1280, 720);
        byte[] photoBytes = new byte[1280 * 720 * 4];
        rng.NextBytes(photoBytes);
        for (int i = 3; i < photoBytes.Length; i += 4)
        {
            photoBytes[i] = 255;
        }

        _sourcePhoto = _window.Canvas.Images.Create(1280, 720);
        _window.Canvas.Images.Update(_sourcePhoto, _photoSrcRect, photoBytes, 1280 * 4);

        // Precompute 500 deterministic 12x16 glyph draw quads across the 1080p viewport.
        _glyphSrcRects = new PixelRect[500];
        _glyphDstRects = new PixelRect[500];
        for (int i = 0; i < _glyphSrcRects.Length; i++)
        {
            int sx = (i * 13) % (512 - 16);
            int sy = ((i * 29) / 512 * 18) % (512 - 16);
            _glyphSrcRects[i] = new PixelRect(sx, sy, 12, 16);

            int row = i / 50;
            int col = i % 50;
            _glyphDstRects[i] = new PixelRect(260 + (col * 14), 84 + (row * 34), 12, 16);
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _window.Dispose();
    }

    [Benchmark(Description = "Clear 1080p (SIMD)")]
    public int Clear_1080p()
    {
        _window.Canvas.Clear(_backdrop);
        return _window.Canvas.Width;
    }

    [Benchmark(Description = "FillRect Opaque 1080p (SIMD)")]
    public int FillRect_Opaque_1080p()
    {
        _window.Canvas.FillRect(0, 0, FrameWidth, FrameHeight, _panelColor);
        return _window.Canvas.Width;
    }

    [Benchmark(Description = "FillRect Alpha-Blend 1080p (SIMD)")]
    public int FillRect_AlphaBlend_1080p()
    {
        _window.Canvas.FillRect(0, 0, FrameWidth, FrameHeight, _alphaOverlay);
        return _window.Canvas.Width;
    }

    [Benchmark(Description = "BlitTintedMask 500 Glyphs (12x16)")]
    public int BlitTintedMask_500Glyphs()
    {
        IPixelCanvas canvas = _window.Canvas;
        PixelRect[] src = _glyphSrcRects;
        PixelRect[] dst = _glyphDstRects;
        for (int i = 0; i < src.Length; i++)
        {
            canvas.BlitTintedMask(_glyphAtlas, src[i], dst[i], _textTint);
        }

        return src.Length;
    }

    [Benchmark(Description = "BlitImage Bilinear 720p to 1080p")]
    public int BlitImage_Bilinear_720pTo1080p()
    {
        _window.Canvas.BlitImage(_sourcePhoto, _photoSrcRect, _fullFrameRect);
        return _window.Canvas.Width;
    }

    [Benchmark(Description = "Composite Full 1080p Desktop Frame")]
    public int CompositeUiFrame_1080p()
    {
        IPixelCanvas canvas = _window.Canvas;
        canvas.Clear(_backdrop);

        // Top bar, sidebar, table panel, and bottom inspector panel.
        canvas.FillRect(0, 0, FrameWidth, 44, _panelColor);
        canvas.FillRect(10, 54, 220, FrameHeight - 84, _panelColor);
        canvas.FillRect(240, 54, FrameWidth - 250, 740, _panelColor);
        canvas.FillRect(240, 804, FrameWidth - 250, FrameHeight - 834, _panelColor);

        // 20 table rows with selection highlight, separator hairlines, and progress bars.
        for (int r = 0; r < 20; r++)
        {
            int y = 96 + (r * 34);
            if (r == 0)
            {
                canvas.FillRect(240, y, FrameWidth - 250, 34, _alphaOverlay);
                canvas.FillRect(240, y, 3, 34, _accentColor);
            }

            canvas.FillRect(240, y + 33, FrameWidth - 250, 1, _backdrop);
            canvas.FillRect(1280, y + 14, 160, 6, _backdrop);
            canvas.FillRect(1280, y + 14, 40 + ((r * 17) % 120), 6, _accentColor);
        }

        // 500 anti-aliased UI glyphs blitted from atlas.
        PixelRect[] src = _glyphSrcRects;
        PixelRect[] dst = _glyphDstRects;
        for (int i = 0; i < src.Length; i++)
        {
            canvas.BlitTintedMask(_glyphAtlas, src[i], dst[i], _textTint);
        }

        return canvas.Width;
    }
}
