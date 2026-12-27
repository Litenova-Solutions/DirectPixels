namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Initial configuration passed to <see cref="IWindowFactory.CreateWindow"/> when creating a desktop or offscreen window.
/// </summary>
public sealed class WindowOptions
{
    /// <summary>
    ///     Initial window title displayed by the compositor, taskbar, or window switcher.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    ///     Desktop application identifier (for example the <c>.desktop</c> file basename on Linux Wayland or AppUserModelID on Windows).
    /// </summary>
    public required string AppId { get; init; }

    /// <summary>
    ///     Initial logical window width in compositor points; must be strictly positive.
    /// </summary>
    public required int LogicalWidth { get; init; }

    /// <summary>
    ///     Initial logical window height in compositor points; must be strictly positive.
    /// </summary>
    public required int LogicalHeight { get; init; }

    /// <summary>
    ///     Minimum logical window width enforced by the window manager; defaults to <c>320</c>.
    /// </summary>
    public int MinWidth { get; init; } = 320;

    /// <summary>
    ///     Minimum logical window height enforced by the window manager; defaults to <c>240</c>.
    /// </summary>
    public int MinHeight { get; init; } = 240;

    /// <summary>
    ///     Requests server-side window decorations when <see langword="true"/>, or borderless client-side chrome when <see langword="false"/>.
    /// </summary>
    public bool UseNativeFrame { get; init; } = true;

    /// <summary>
    ///     Fallback logical-to-physical DPI scale used before the display server reports an output scale; defaults to <c>1.0f</c>.
    /// </summary>
    public float InitialDpiScale { get; init; } = 1.0f;
}
