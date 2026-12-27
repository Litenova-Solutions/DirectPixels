using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Input;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     <see cref="IWindowChrome"/> implementation forwarding title, cursor, decoration, hit-testing, and activation requests to Wayland shell collaborators.
/// </summary>
internal sealed class WaylandWindowChrome : IWindowChrome
{
    /// <summary>Active display connection for flushing cursor changes.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Owning <c>xdg-shell</c> window controller.</summary>
    private readonly XdgShellWindow _shellWindow;

    /// <summary>Seat managing pointer cursor and borderless hit-testing.</summary>
    private readonly WaylandSeat _seat;

    /// <summary>Optional <c>xdg_activation_v1</c> helper.</summary>
    private readonly XdgActivationClient _activation;

    /// <summary>Initializes the Wayland chrome controller.</summary>
    /// <param name="connection">Active display connection.</param>
    /// <param name="shellWindow">Shell window controller.</param>
    /// <param name="seat">Seat input controller.</param>
    /// <param name="activation">Window activation helper.</param>
    public WaylandWindowChrome(
        WaylandConnection connection,
        XdgShellWindow shellWindow,
        WaylandSeat seat,
        XdgActivationClient activation)
    {
        _connection = connection;
        _shellWindow = shellWindow;
        _seat = seat;
        _activation = activation;
    }

    /// <inheritdoc />
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _shellWindow.SetTitle(title);
    }

    /// <inheritdoc />
    public void SetCursor(PointerCursor cursor)
    {
        if (_seat.SetCursor(cursor))
        {
            _connection.Flush();
        }
    }

    /// <inheritdoc />
    public void SetNativeFrame(bool useNativeFrame)
        => _shellWindow.SetNativeFrame(useNativeFrame);

    /// <inheritdoc />
    public void SetHitTestClassifier(IWindowHitTestClassifier? classifier)
        => _seat.SetHitTestClassifier(classifier);

    /// <inheritdoc />
    public void Minimize()
        => _shellWindow.Minimize();

    /// <inheritdoc />
    public void ToggleMaximize()
        => _shellWindow.ToggleMaximize();

    /// <inheritdoc />
    public void RequestActivation()
        => _activation.RequestActivation(_seat.LastInputSerial);
}
