using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Narrow host boundary allowing <see cref="WaylandPointer"/> to read window geometry and initiate borderless move or resize operations.
/// </summary>
internal interface IPointerWindowHost
{
    /// <summary>Current logical window size in compositor points.</summary>
    PixelSize LogicalSize { get; }

    /// <summary>Current logical-to-physical DPI scale factor.</summary>
    float DpiScale { get; }

    /// <summary>Whether the window currently uses native compositor decorations.</summary>
    bool UseNativeFrame { get; }

    /// <summary>Requests an interactive compositor window move for <paramref name="serial"/>.</summary>
    /// <param name="serial">Pointer button press serial.</param>
    void StartInteractiveMove(uint serial);

    /// <summary>Requests an interactive compositor edge or corner resize for <paramref name="serial"/>.</summary>
    /// <param name="serial">Pointer button press serial.</param>
    /// <param name="region">Classified border resize region.</param>
    void StartInteractiveResize(uint serial, WindowHitRegion region);
}
