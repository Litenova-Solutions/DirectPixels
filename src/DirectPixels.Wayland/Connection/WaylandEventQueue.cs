using DirectPixels.Abstractions.Input;

namespace DirectPixels.Wayland.Connection;

/// <summary>
///     Thread-safe ring-buffered FIFO queue of <see cref="WindowEvent"/> instances that coalesces consecutive matching pointer moves.
/// </summary>
internal sealed class WaylandEventQueue
{
    /// <summary>Synchronization lock guarding the ring buffer.</summary>
    private readonly Lock _lock = new();

    /// <summary>Power-of-two ring buffer storage.</summary>
    private WindowEvent?[] _items = new WindowEvent?[32];

    /// <summary>Index of the oldest queued item.</summary>
    private int _head;

    /// <summary>Number of currently queued events.</summary>
    private int _count;

    /// <summary>Appends <paramref name="windowEvent"/> to the queue, coalescing consecutive pointer motion events with identical button state.</summary>
    /// <param name="windowEvent">Event to enqueue.</param>
    public void Enqueue(WindowEvent windowEvent)
    {
        lock (_lock)
        {
            int mask = _items.Length - 1;
            if (_count > 0 && windowEvent is WindowEvent.PointerMove nextMove)
            {
                int tail = (_head + _count - 1) & mask;
                if (_items[tail] is WindowEvent.PointerMove prevMove
                    && prevMove.PrimaryButtonHeld == nextMove.PrimaryButtonHeld)
                {
                    _items[tail] = nextMove;
                    return;
                }
            }

            if (_count == _items.Length)
            {
                Grow();
                mask = _items.Length - 1;
            }

            _items[(_head + _count) & mask] = windowEvent;
            _count++;
        }
    }

    /// <summary>Attempts to remove and return the oldest queued event.</summary>
    /// <param name="windowEvent">Dequeued event when available; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when an event was dequeued; otherwise <see langword="false"/>.</returns>
    public bool TryDequeue(out WindowEvent? windowEvent)
    {
        lock (_lock)
        {
            if (_count > 0)
            {
                windowEvent = _items[_head];
                _items[_head] = null;
                _head = (_head + 1) & (_items.Length - 1);
                _count--;
                return true;
            }
        }

        windowEvent = null;
        return false;
    }

    /// <summary>Doubles the ring buffer capacity while preserving FIFO ordering.</summary>
    private void Grow()
    {
        int oldLen = _items.Length;
        WindowEvent?[] next = new WindowEvent?[oldLen * 2];
        int firstLen = oldLen - _head;
        Array.Copy(_items, _head, next, 0, firstLen);
        if (_head > 0)
        {
            Array.Copy(_items, 0, next, firstLen, _head);
        }

        _items = next;
        _head = 0;
    }
}
