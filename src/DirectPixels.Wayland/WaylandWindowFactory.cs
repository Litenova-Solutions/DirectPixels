using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Interop;
using DirectPixels.Wayland.Shell;

namespace DirectPixels.Wayland;

/// <summary>
///     Creates native Linux Wayland desktop windows backed by <c>xdg-shell</c>, multi-buffered <c>wl_shm</c>, <c>libxkbcommon</c>, and the SIMD pixel compositor.
/// </summary>
public sealed class WaylandWindowFactory : IWindowFactory
{
    /// <summary>
    ///     Initializes a <see cref="WaylandWindowFactory"/> instance.
    /// </summary>
    private WaylandWindowFactory()
    {
    }

    /// <inheritdoc />
    public string BackendName => "Linux (Wayland SHM)";

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
            {
                return false;
            }

            return WaylandBindings.TryEnsureLoaded();
        }
    }

    /// <summary>
    ///     Returns a new <see cref="IWindowFactory"/> instance targeting the active Linux Wayland session.
    /// </summary>
    /// <returns>A Wayland window factory.</returns>
    public static IWindowFactory CreateDefault()
        => new WaylandWindowFactory();

    /// <inheritdoc />
    public IWindow CreateWindow(WindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.LogicalWidth, nameof(options));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.LogicalHeight, nameof(options));
        return new WaylandWindow(options);
    }
}
