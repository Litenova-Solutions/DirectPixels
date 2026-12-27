using DirectPixels.Abstractions.Input;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Delivers queued input, resize, lifecycle, and cross-thread wakeup events for an <see cref="IWindow"/>.
/// </summary>
/// <remarks>
///     <see cref="TryPoll"/> and <see cref="Wait"/> must be called from the thread that created the window.
///     <see cref="Wake"/> is thread-safe and may be called from any background worker thread to interrupt <see cref="Wait"/>.
/// </remarks>
public interface IWindowEventSource
{
    /// <summary>
    ///     Dispatches pending platform messages without blocking and dequeues the next event if one is ready.
    /// </summary>
    /// <param name="windowEvent">Dequeued event when this method returns <see langword="true"/>; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if an event was dequeued; otherwise <see langword="false"/>.</returns>
    bool TryPoll(out WindowEvent? windowEvent);

    /// <summary>
    ///     Blocks until an event arrives, <see cref="Wake"/> is called, or <paramref name="timeoutMilliseconds"/> elapses.
    /// </summary>
    /// <param name="timeoutMilliseconds">Maximum wait duration in milliseconds, <c>0</c> for a non-blocking poll, or a negative value to wait indefinitely.</param>
    /// <param name="windowEvent">Dequeued event when this method returns <see langword="true"/>; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if an event was dequeued before the timeout elapsed; otherwise <see langword="false"/>.</returns>
    bool Wait(int timeoutMilliseconds, out WindowEvent? windowEvent);

    /// <summary>
    ///     Thread-safely interrupts a blocked <see cref="Wait"/> call and enqueues a <see cref="WindowEvent.Wakeup"/> event.
    /// </summary>
    void Wake();
}
