using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster.Composition;

namespace DirectPixels.Raster.Offscreen;

/// <summary>
///     Headless in-memory <see cref="IWindow"/> backed by a managed BGRA8888 pixel array and a <see cref="SimdFramebufferCanvas"/>.
/// </summary>
internal sealed class OffscreenWindow : IWindow
{
    /// <summary>
    ///     Logical window dimensions in compositor points.
    /// </summary>
    private readonly PixelSize _logicalSize;

    /// <summary>
    ///     Physical framebuffer dimensions in pixels.
    /// </summary>
    private readonly PixelSize _physicalSize;

    /// <summary>
    ///     Logical-to-physical DPI scale factor.
    /// </summary>
    private readonly float _dpiScale;

    /// <summary>
    ///     Managed BGRA8888 framebuffer backing <see cref="_canvas"/>.
    /// </summary>
    private readonly uint[] _pixels;

    /// <summary>
    ///     SIMD 2D pixel canvas bound to <see cref="_pixels"/>.
    /// </summary>
    private readonly SimdFramebufferCanvas _canvas;

    /// <summary>
    ///     In-memory event queue and wakeup source.
    /// </summary>
    private readonly OffscreenEventSource _events;

    /// <summary>
    ///     In-memory chrome controller.
    /// </summary>
    private readonly OffscreenWindowChrome _chrome;

    /// <summary>
    ///     In-memory clipboard store.
    /// </summary>
    private readonly OffscreenClipboard _clipboard;

    /// <summary>
    ///     Tracks whether this window has already been disposed.
    /// </summary>
    private bool _disposed;

    /// <summary>
    ///     Initializes a headless offscreen window with the given physical size, DPI scale, and initial options.
    /// </summary>
    /// <param name="physicalWidth">Framebuffer width in physical pixels.</param>
    /// <param name="physicalHeight">Framebuffer height in physical pixels.</param>
    /// <param name="dpiScale">Logical-to-physical DPI scale factor.</param>
    /// <param name="options">Window creation options.</param>
    public OffscreenWindow(int physicalWidth, int physicalHeight, float dpiScale, WindowOptions options)
    {
        _dpiScale = dpiScale;
        _physicalSize = new PixelSize(physicalWidth, physicalHeight);
        _logicalSize = new PixelSize(
            Math.Max(1, (int)MathF.Round(physicalWidth / dpiScale)),
            Math.Max(1, (int)MathF.Round(physicalHeight / dpiScale)));

        _pixels = new uint[checked(physicalWidth * physicalHeight)];
        _canvas = new SimdFramebufferCanvas();
        _canvas.BindManagedBuffer(_pixels, physicalWidth, physicalHeight);

        _events = new OffscreenEventSource();
        _chrome = new OffscreenWindowChrome(options, _events);
        _clipboard = new OffscreenClipboard();
    }

    /// <inheritdoc />
    public string BackendName => "Offscreen (SIMD)";

    /// <inheritdoc />
    public WindowMetrics Metrics => new(_logicalSize, _physicalSize, _dpiScale, _chrome.State);

    /// <inheritdoc />
    public IPixelCanvas Canvas => _canvas;

    /// <inheritdoc />
    public IWindowEventSource Events => _events;

    /// <inheritdoc />
    public IWindowChrome Chrome => _chrome;

    /// <inheritdoc />
    public IClipboard Clipboard => _clipboard;

    /// <inheritdoc />
    public bool IsFramePending => false;

    /// <inheritdoc />
    public void PrepareFrame()
    {
    }

    /// <inheritdoc />
    public void Present()
        => _canvas.ConsumeDamageRect();

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _canvas.Dispose();
        _events.Dispose();
    }
}
