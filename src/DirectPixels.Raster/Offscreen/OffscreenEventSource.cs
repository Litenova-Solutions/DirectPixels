using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Raster.Offscreen;

/// <summary>
///     Thread-safe in-memory <see cref="IWindowEventSource"/> supporting cross-thread <see cref="Wake"/> signaling for headless windows.
/// </summary>
internal sealed class OffscreenEventSource : IWindowEventSource, IDisposable
{
    /// <summary>
    ///     FIFO event queue guarded by <see cref="_sync"/>.
    /// </summary>
    private readonly Queue<WindowEvent> _queue = new();

    /// <summary>
    ///     Synchronization lock protecting <see cref="_queue"/> and disposal state.
    /// </summary>
    private readonly Lock _sync = new();

    /// <summary>
    ///     Signal interrupting blocked <see cref="Wait"/> calls when <see cref="Wake"/> is invoked.
    /// </summary>
    private readonly ManualResetEventSlim _wakeSignal = new(false);

    /// <summary>
    ///     Tracks whether this event source has been disposed.
    /// </summary>
    private bool _disposed;

    /// <inheritdoc />
    public bool TryPoll(out WindowEvent? windowEvent)
    {
        lock (_sync)
        {
            if (!_disposed && _queue.Count > 0)
            {
                windowEvent = _queue.Dequeue();
                if (_queue.Count == 0)
                {
                    _wakeSignal.Reset();
                }

                return true;
            }
        }

        windowEvent = null;
        return false;
    }

    /// <inheritdoc />
    public bool Wait(int timeoutMilliseconds, out WindowEvent? windowEvent)
    {
        if (TryPoll(out windowEvent))
        {
            return true;
        }

        if (_disposed || timeoutMilliseconds == 0)
        {
            windowEvent = null;
            return false;
        }

        long startMs = Environment.TickCount64;
        while (!_disposed)
        {
            int waitMs = timeoutMilliseconds < 0
                ? Timeout.Infinite
                : (int)Math.Max(0, timeoutMilliseconds - (Environment.TickCount64 - startMs));

            bool signaled = _wakeSignal.Wait(waitMs);
            if (TryPoll(out windowEvent))
            {
                return true;
            }

            if (!signaled || (timeoutMilliseconds >= 0 && Environment.TickCount64 - startMs >= timeoutMilliseconds))
            {
                break;
            }

            lock (_sync)
            {
                if (_queue.Count == 0)
                {
                    _wakeSignal.Reset();
                }
            }
        }

        windowEvent = null;
        return false;
    }

    /// <inheritdoc />
    public void Wake()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _queue.Enqueue(new WindowEvent.Wakeup());
        }

        _wakeSignal.Set();
    }

    /// <summary>
    ///     Enqueues a window event and wakes any waiting caller.
    /// </summary>
    /// <param name="windowEvent">Event to enqueue.</param>
    public void Enqueue(WindowEvent windowEvent)
    {
        ArgumentNullException.ThrowIfNull(windowEvent);
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _queue.Enqueue(windowEvent);
        }

        _wakeSignal.Set();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _queue.Clear();
        }

        _wakeSignal.Set();
        _wakeSignal.Dispose();
    }
}
