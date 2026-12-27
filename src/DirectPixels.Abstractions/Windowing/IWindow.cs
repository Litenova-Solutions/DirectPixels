using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Native desktop or offscreen window combining a 2D <see cref="IPixelCanvas"/>, event loop, chrome controls, and clipboard access.
/// </summary>
/// <remarks>
///     Each rendered frame follows a strict three-step cycle: call <see cref="PrepareFrame"/> to acquire a free backbuffer,
///     draw through <see cref="Canvas"/>, and call <see cref="Present"/> to commit damaged regions to the display server.
/// </remarks>
public interface IWindow : IDisposable
{
    /// <summary>
    ///     Human-readable identifier of the active display backend (for example <c>Linux (Wayland SHM)</c> or <c>Offscreen (SIMD)</c>).
    /// </summary>
    string BackendName { get; }

    /// <summary>
    ///     Current snapshot of logical size, physical pixel size, DPI scale, and window state.
    /// </summary>
    WindowMetrics Metrics { get; }

    /// <summary>
    ///     Immediate-mode 2D pixel canvas bound to the active backbuffer.
    /// </summary>
    IPixelCanvas Canvas { get; }

    /// <summary>
    ///     Event queue and thread-safe wakeup source for this window.
    /// </summary>
    IWindowEventSource Events { get; }

    /// <summary>
    ///     Window title, cursor, frame mode, hit-testing, and compositor state controls.
    /// </summary>
    IWindowChrome Chrome { get; }

    /// <summary>
    ///     System clipboard bound to this window session.
    /// </summary>
    IClipboard Clipboard { get; }

    /// <summary>
    ///     Indicates whether the compositor has not yet signaled readiness for the next VSync frame.
    ///     Interactive loops should coalesce input and defer redraws while this is <see langword="true"/>.
    /// </summary>
    bool IsFramePending { get; }

    /// <summary>
    ///     Acquires a free backbuffer from the surface pool and binds <see cref="Canvas"/> to it before drawing a frame.
    /// </summary>
    void PrepareFrame();

    /// <summary>
    ///     Commits the rendered backbuffer and accumulated damage rectangle to the compositor.
    /// </summary>
    void Present();
}
