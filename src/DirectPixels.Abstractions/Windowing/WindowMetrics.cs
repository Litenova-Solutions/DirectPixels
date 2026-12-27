using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Immutable snapshot of a window's logical dimensions, physical framebuffer dimensions, DPI scale, and presentation state.
/// </summary>
/// <param name="LogicalSize">Window dimensions in logical compositor points.</param>
/// <param name="PhysicalSize">Framebuffer dimensions in physical pixels.</param>
/// <param name="DpiScale">Ratio of physical pixels to logical points (for example <c>1.25f</c> at 125% scaling).</param>
/// <param name="State">Current presentation state of the window.</param>
public readonly record struct WindowMetrics(
    PixelSize LogicalSize,
    PixelSize PhysicalSize,
    float DpiScale,
    WindowState State)
{
    /// <summary>
    ///     Indicates whether the window is currently in the <see cref="WindowState.Maximized"/> state.
    /// </summary>
    public bool IsMaximized => State == WindowState.Maximized;
}
