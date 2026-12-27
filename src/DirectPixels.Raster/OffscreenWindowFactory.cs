using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster.Offscreen;

namespace DirectPixels.Raster;

/// <summary>
///     Creates headless in-memory <see cref="IWindow"/> surfaces backed by the SIMD BGRA8888 compositor without requiring any OS display server.
/// </summary>
public sealed class OffscreenWindowFactory : IWindowFactory
{
    /// <summary>
    ///     Initializes an <see cref="OffscreenWindowFactory"/> instance.
    /// </summary>
    private OffscreenWindowFactory()
    {
    }

    /// <inheritdoc />
    public string BackendName => "Offscreen (SIMD)";

    /// <inheritdoc />
    public bool IsAvailable => true;

    /// <summary>
    ///     Returns a new <see cref="IWindowFactory"/> instance for creating headless offscreen windows.
    /// </summary>
    /// <returns>An offscreen window factory.</returns>
    public static IWindowFactory CreateDefault()
        => new OffscreenWindowFactory();

    /// <inheritdoc />
    public IWindow CreateWindow(WindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.LogicalWidth, nameof(options));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.LogicalHeight, nameof(options));

        float scale = options.InitialDpiScale > 0.1f ? options.InitialDpiScale : 1.0f;
        int physicalWidth = Math.Max(1, (int)MathF.Round(options.LogicalWidth * scale));
        int physicalHeight = Math.Max(1, (int)MathF.Round(options.LogicalHeight * scale));
        return new OffscreenWindow(physicalWidth, physicalHeight, scale, options);
    }

    /// <summary>
    ///     Creates an offscreen <see cref="IWindow"/> directly from exact physical pixel dimensions and DPI scale.
    /// </summary>
    /// <param name="physicalWidth">Framebuffer width in physical pixels; must be strictly positive.</param>
    /// <param name="physicalHeight">Framebuffer height in physical pixels; must be strictly positive.</param>
    /// <param name="dpiScale">Logical-to-physical scale factor reported by <see cref="IWindow.Metrics"/>.</param>
    /// <returns>An initialized offscreen window.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="physicalWidth"/> or <paramref name="physicalHeight"/> is non-positive.</exception>
    public static IWindow CreateSurface(int physicalWidth, int physicalHeight, float dpiScale = 1.0f)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(physicalWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(physicalHeight);

        float scale = dpiScale > 0.1f ? dpiScale : 1.0f;
        WindowOptions options = new()
        {
            Title = "Offscreen",
            AppId = "directpixels.offscreen",
            LogicalWidth = Math.Max(1, (int)MathF.Round(physicalWidth / scale)),
            LogicalHeight = Math.Max(1, (int)MathF.Round(physicalHeight / scale)),
            InitialDpiScale = scale,
        };

        return new OffscreenWindow(physicalWidth, physicalHeight, scale, options);
    }
}
