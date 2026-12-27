using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Input;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     <see cref="IWindowEventSource"/> implementation pumping the Wayland display socket, key-repeat timers, and cross-thread wakeups.
/// </summary>
internal sealed class WaylandEventSource : IWindowEventSource
{
    /// <summary>Active Wayland socket connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>FIFO event queue populated by Wayland dispatchers.</summary>
    private readonly WaylandEventQueue _queue;

    /// <summary>Seat managing keyboard repeat timers.</summary>
    private readonly WaylandSeat _seat;

    /// <summary>Delegate reporting whether the owning window has been disposed.</summary>
    private readonly Func<bool> _isDisposed;

    /// <summary>Initializes the Wayland event source.</summary>
    /// <param name="connection">Active Wayland connection.</param>
    /// <param name="queue">Event queue.</param>
    /// <param name="seat">Seat managing keyboard auto-repeat.</param>
    /// <param name="isDisposed">Disposal probe delegate.</param>
    public WaylandEventSource(
        WaylandConnection connection,
        WaylandEventQueue queue,
        WaylandSeat seat,
        Func<bool> isDisposed)
    {
        _connection = connection;
        _queue = queue;
        _seat = seat;
        _isDisposed = isDisposed;
    }

    /// <inheritdoc />
    public bool TryPoll(out WindowEvent? windowEvent)
    {
        if (!_isDisposed())
        {
            _connection.DispatchPending();
            _seat.FlushRepeats();
        }

        return _queue.TryDequeue(out windowEvent);
    }

    /// <inheritdoc />
    public bool Wait(int timeoutMilliseconds, out WindowEvent? windowEvent)
    {
        if (TryPoll(out windowEvent))
        {
            return true;
        }

        if (_isDisposed() || timeoutMilliseconds == 0)
        {
            windowEvent = null;
            return false;
        }

        return _connection.WaitEvent(
            timeoutMilliseconds,
            _queue,
            () => _seat.GetRepeatWaitMs(Environment.TickCount64),
            _seat.FlushRepeats,
            out windowEvent);
    }

    /// <inheritdoc />
    public void Wake()
        => _connection.Wake();
}
