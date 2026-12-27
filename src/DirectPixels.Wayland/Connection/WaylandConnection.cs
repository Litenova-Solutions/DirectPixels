using DirectPixels.Abstractions.Input;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Connection;

/// <summary>
///     Owns the <c>wl_display</c> socket connection and Linux <c>eventfd</c> wake handle for non-blocking dispatch and <c>poll</c>-based waiting.
/// </summary>
internal sealed unsafe class WaylandConnection : IDisposable
{
    /// <summary>Native <c>wl_display</c> handle.</summary>
    private nint _display;

    /// <summary>Linux <c>eventfd</c> descriptor signaling cross-thread wakeups.</summary>
    private int _wakeFd = -1;

    /// <summary>Indicates whether the connection has been disposed.</summary>
    private bool _disposed;

    /// <summary>
    ///     Connects to the default Wayland compositor socket and initializes the wakeup <c>eventfd</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when <c>libwayland-client.so.0</c> cannot be loaded or compositor connection fails.</exception>
    public WaylandConnection()
    {
        if (!WaylandBindings.TryEnsureLoaded())
        {
            throw new InvalidOperationException("libwayland-client.so.0 could not be loaded.");
        }

        _display = WaylandBindings.DisplayConnect(null);
        if (_display == 0)
        {
            throw new InvalidOperationException("Failed to connect to the Wayland display compositor.");
        }

        _wakeFd = LibcBindings.EventFd(0u, LibcBindings.EfdNonblock | LibcBindings.EfdCloexec);
    }

    /// <summary>Connected native <c>wl_display</c> handle.</summary>
    public nint Display => _display;

    /// <summary>Flushes buffered outgoing Wayland requests to the compositor socket.</summary>
    public void Flush()
    {
        if (!_disposed && _display != 0)
        {
            _ = WaylandBindings.DisplayFlush(_display);
        }
    }

    /// <summary>Dispatches already-queued compositor events without blocking on the socket.</summary>
    public void DispatchPending()
    {
        if (!_disposed && _display != 0)
        {
            _ = WaylandBindings.DisplayDispatchPending(_display);
        }
    }

    /// <summary>Performs a synchronous roundtrip with the compositor.</summary>
    /// <returns>Dispatched event count, or <c>-1</c> on error.</returns>
    public int Roundtrip()
        => !_disposed && _display != 0 ? WaylandBindings.DisplayRoundtrip(_display) : -1;

    /// <summary>Reads and dispatches events from the compositor socket.</summary>
    /// <returns>Dispatched event count, or <c>-1</c> on error.</returns>
    public int Dispatch()
        => !_disposed && _display != 0 ? WaylandBindings.DisplayDispatch(_display) : -1;

    /// <summary>Thread-safely writes to the wakeup <c>eventfd</c> to interrupt any active <see cref="WaitEvent"/> call.</summary>
    public void Wake()
    {
        int fd = Volatile.Read(ref _wakeFd);
        if (fd < 0)
        {
            return;
        }

        ulong increment = 1;
        _ = LibcBindings.Write(fd, &increment, (nuint)sizeof(ulong));
    }

    /// <summary>Polls the Wayland socket once up to <paramref name="timeoutMilliseconds"/> and dispatches any arrived events.</summary>
    /// <param name="timeoutMilliseconds">Maximum wait duration in milliseconds.</param>
    public void PollDisplayOnce(int timeoutMilliseconds)
    {
        if (_disposed || _display == 0)
        {
            return;
        }

        if (WaylandBindings.DisplayPrepareRead(_display) == 0)
        {
            _ = WaylandBindings.DisplayFlush(_display);
            LibcBindings.PollFd pfd = new()
            {
                Fd = WaylandBindings.DisplayGetFd(_display),
                Events = LibcBindings.PollIn,
            };

            if (LibcBindings.Poll(&pfd, 1, timeoutMilliseconds) > 0 && (pfd.Revents & LibcBindings.PollIn) != 0)
            {
                if (WaylandBindings.DisplayReadEvents(_display) == 0)
                {
                    _ = WaylandBindings.DisplayDispatchPending(_display);
                }
            }
            else
            {
                WaylandBindings.DisplayCancelRead(_display);
            }
        }
        else
        {
            _ = WaylandBindings.DisplayDispatchPending(_display);
        }
    }

    /// <summary>
    ///     Blocks until a Wayland event arrives, key repeat fires, <see cref="Wake"/> signals, or <paramref name="timeoutMilliseconds"/> elapses.
    /// </summary>
    /// <param name="timeoutMilliseconds">Wait timeout in milliseconds, or negative to wait indefinitely.</param>
    /// <param name="queue">Destination event queue.</param>
    /// <param name="getRepeatWaitMs">Callback returning milliseconds until the next key repeat, or <c>-1</c>.</param>
    /// <param name="flushRepeats">Callback emitting any due key repeat events.</param>
    /// <param name="windowEvent">Dequeued event when available.</param>
    /// <returns><see langword="true"/> if an event was dequeued; otherwise <see langword="false"/>.</returns>
    public bool WaitEvent(
        int timeoutMilliseconds,
        WaylandEventQueue queue,
        Func<int> getRepeatWaitMs,
        Action flushRepeats,
        out WindowEvent? windowEvent)
    {
        if (_disposed || _display == 0)
        {
            windowEvent = null;
            return false;
        }

        long startMs = Environment.TickCount64;
        int remainingMs = timeoutMilliseconds < 0 ? -1 : timeoutMilliseconds;
        LibcBindings.PollFd* fds = stackalloc LibcBindings.PollFd[2];

        while (!_disposed)
        {
            int repeatWait = getRepeatWaitMs();
            int pollTimeout = remainingMs;
            if (repeatWait >= 0 && (pollTimeout < 0 || repeatWait < pollTimeout))
            {
                pollTimeout = repeatWait;
            }

            while (WaylandBindings.DisplayPrepareRead(_display) != 0)
            {
                _ = WaylandBindings.DisplayDispatchPending(_display);
                flushRepeats();
                if (queue.TryDequeue(out windowEvent))
                {
                    return true;
                }
            }

            _ = WaylandBindings.DisplayFlush(_display);

            fds[0].Fd = WaylandBindings.DisplayGetFd(_display);
            fds[0].Events = LibcBindings.PollIn;
            fds[0].Revents = 0;

            nuint nfds = 1;
            if (_wakeFd >= 0)
            {
                fds[1].Fd = _wakeFd;
                fds[1].Events = LibcBindings.PollIn;
                fds[1].Revents = 0;
                nfds = 2;
            }

            int pollResult = LibcBindings.Poll(fds, nfds, pollTimeout);
            if (pollResult > 0 && (fds[0].Revents & LibcBindings.PollIn) != 0)
            {
                if (WaylandBindings.DisplayReadEvents(_display) == 0)
                {
                    _ = WaylandBindings.DisplayDispatchPending(_display);
                }
            }
            else
            {
                WaylandBindings.DisplayCancelRead(_display);
                if (pollResult > 0 && (fds[0].Revents & (LibcBindings.PollErr | LibcBindings.PollHup)) != 0)
                {
                    queue.Enqueue(new WindowEvent.CloseRequested());
                }
            }

            if (nfds == 2 && pollResult > 0 && (fds[1].Revents & LibcBindings.PollIn) != 0)
            {
                DrainWakeFd();
                queue.Enqueue(new WindowEvent.Wakeup());
            }

            flushRepeats();
            if (queue.TryDequeue(out windowEvent))
            {
                return true;
            }

            if (timeoutMilliseconds >= 0)
            {
                long elapsed = Environment.TickCount64 - startMs;
                if (elapsed >= timeoutMilliseconds)
                {
                    windowEvent = null;
                    return false;
                }

                remainingMs = (int)Math.Max(0, timeoutMilliseconds - elapsed);
            }
        }

        windowEvent = null;
        return false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_display != 0)
        {
            WaylandBindings.DisplayDisconnect(_display);
            _display = 0;
        }

        int wakeFd = Interlocked.Exchange(ref _wakeFd, -1);
        if (wakeFd >= 0)
        {
            _ = LibcBindings.Close(wakeFd);
        }
    }

    /// <summary>Drains accumulated wakeup counters from <see cref="_wakeFd"/>.</summary>
    private void DrainWakeFd()
    {
        int fd = Volatile.Read(ref _wakeFd);
        if (fd < 0)
        {
            return;
        }

        ulong value;
        while (LibcBindings.Read(fd, &value, (nuint)sizeof(ulong)) > 0)
        {
        }
    }
}
