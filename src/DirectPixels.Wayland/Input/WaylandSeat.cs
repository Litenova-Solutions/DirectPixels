using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Listens to <c>wl_seat</c> capability advertisements and owns the seat's <see cref="WaylandPointer"/> and <see cref="WaylandKeyboard"/>.
/// </summary>
internal sealed unsafe class WaylandSeat : IDisposable
{
    /// <summary>Bound Wayland globals.</summary>
    private readonly WaylandGlobals _globals;

    /// <summary>Event queue shared with pointer and keyboard devices.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>Window host passed to <see cref="WaylandPointer"/>.</summary>
    private readonly IPointerWindowHost _windowHost;

    /// <summary>Pinned handle passed as dispatcher user data.</summary>
    private GCHandle _selfHandle;

    /// <summary>Active pointer device when advertised by the seat.</summary>
    private WaylandPointer? _pointer;

    /// <summary>Active keyboard device when advertised by the seat.</summary>
    private WaylandKeyboard? _keyboard;

    /// <summary>Cached borderless hit-test classifier applied when pointer binds.</summary>
    private IWindowHitTestClassifier? _hitTestClassifier;

    /// <summary>Cached requested cursor applied when pointer binds.</summary>
    private PointerCursor _requestedCursor = PointerCursor.Arrow;

    /// <summary>Indicates whether seat resources have been disposed.</summary>
    private bool _disposed;

    /// <summary>Attaches a capability listener to <paramref name="globals"/>'s <c>wl_seat</c>.</summary>
    /// <param name="globals">Bound Wayland globals.</param>
    /// <param name="events">Event queue receiving input events.</param>
    /// <param name="windowHost">Window host for pointer coordinate scaling and interactive move/resize.</param>
    public WaylandSeat(WaylandGlobals globals, WaylandEventQueue events, IPointerWindowHost windowHost)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(windowHost);

        _globals = globals;
        _events = events;
        _windowHost = windowHost;
        _selfHandle = GCHandle.Alloc(this);

        if (_globals.Seat != 0)
        {
            _ = WaylandBindings.ProxyAddDispatcher(
                _globals.Seat,
                &SeatDispatcher,
                null,
                (void*)GCHandle.ToIntPtr(_selfHandle));
        }
    }

    /// <summary>Most recent input serial observed from either the pointer or the keyboard.</summary>
    public uint LastInputSerial
    {
        get
        {
            uint ptrSerial = _pointer?.LastInputSerial ?? 0u;
            uint kbdSerial = _keyboard?.LastInputSerial ?? 0u;
            return Math.Max(ptrSerial, kbdSerial);
        }
    }

    /// <summary>Currently active modifier keys from the seat keyboard.</summary>
    public WindowKeyModifiers CurrentModifiers => _keyboard?.CurrentModifiers ?? WindowKeyModifiers.None;

    /// <summary>Returns milliseconds until the next keyboard repeat event, or <c>-1</c> when idle.</summary>
    /// <param name="nowMs">Current monotonic tick count in milliseconds.</param>
    /// <returns>Milliseconds until next repeat, or <c>-1</c>.</returns>
    public int GetRepeatWaitMs(long nowMs)
        => _keyboard?.GetRepeatWaitMs(nowMs) ?? -1;

    /// <summary>Emits any due repeated keyboard events.</summary>
    public void FlushRepeats()
        => _keyboard?.FlushRepeats();

    /// <summary>Registers or clears the borderless hit-test classifier.</summary>
    /// <param name="classifier">Hit-test classifier, or <see langword="null"/> to disable.</param>
    public void SetHitTestClassifier(IWindowHitTestClassifier? classifier)
    {
        _hitTestClassifier = classifier;
        _pointer?.SetHitTestClassifier(classifier);
    }

    /// <summary>Requests a cursor shape change on the seat pointer.</summary>
    /// <param name="cursor">Desired cursor shape.</param>
    /// <returns><see langword="true"/> if immediately applied; otherwise <see langword="false"/>.</returns>
    public bool SetCursor(PointerCursor cursor)
    {
        _requestedCursor = cursor;
        return _pointer?.SetCursor(cursor) ?? false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pointer?.Dispose();
        _pointer = null;
        _keyboard?.Dispose();
        _keyboard = null;

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Unmanaged Wayland callback handling <c>wl_seat.capabilities</c>.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Seat proxy handle.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = capabilities).</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire arguments.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int SeatDispatcher(
        void* implementation,
        void* target,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (opcode != 0u || target == null || args == null)
        {
            return 0;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)target);
        if (userData == 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated || handle.Target is not WaylandSeat self || self._disposed)
        {
            return 0;
        }

        self.HandleCapabilities(args[0].U);
        return 0;
    }

    /// <summary>Lazily binds pointer and keyboard devices advertised by <paramref name="capabilities"/>.</summary>
    /// <param name="capabilities">Seat capability bitmask.</param>
    private void HandleCapabilities(uint capabilities)
    {
        if ((capabilities & WaylandProtocolTables.SeatCapabilityPointer) != 0 && _pointer is null)
        {
            _pointer = new WaylandPointer(_globals, _events, _windowHost, () => CurrentModifiers);
            _pointer.SetHitTestClassifier(_hitTestClassifier);
            _ = _pointer.SetCursor(_requestedCursor);
        }

        if ((capabilities & WaylandProtocolTables.SeatCapabilityKeyboard) != 0 && _keyboard is null)
        {
            _keyboard = new WaylandKeyboard(_globals.Seat, _globals.SeatVersion, _events);
        }
    }
}
