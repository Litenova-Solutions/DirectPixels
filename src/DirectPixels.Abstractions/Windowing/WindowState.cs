using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     High-level presentation state of a top-level desktop window.
/// </summary>
public enum WindowState : byte
{
    /// <summary>
    ///     Standard floating or tiled window state.
    /// </summary>
    Normal = 0,

    /// <summary>
    ///     Window is maximized to fill the active monitor work area.
    /// </summary>
    Maximized = 1,

    /// <summary>
    ///     Window is minimized or hidden from the active desktop workspace.
    /// </summary>
    Minimized = 2,

    /// <summary>
    ///     Window occupies the full display output without chrome.
    /// </summary>
    Fullscreen = 3,
}
