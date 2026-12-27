using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Owns the <c>wl_pointer</c> proxy and <see cref="WaylandCursorController"/>, handling enter/leave, motion, multi-click detection, high-resolution scroll, and borderless move or resize.
/// </summary>
internal sealed unsafe class WaylandPointer : IDisposable
{
    /// <summary>Event queue receiving pointer events.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>Window host supplying scale/size and interactive move/resize hooks.</summary>
    private readonly IPointerWindowHost _windowHost;

    /// <summary>Delegate reading the active keyboard modifier mask.</summary>
    private readonly Func<WindowKeyModifiers> _getModifiers;

    /// <summary>Negotiated <c>wl_seat</c> protocol version.</summary>
    private readonly uint _seatVersion;

    /// <summary>Cursor shape controller bound to <see cref="_pointerProxy"/>.</summary>
    private readonly WaylandCursorController? _cursorController;

    /// <summary>Pinned handle passed as dispatcher user data.</summary>
    private GCHandle _selfHandle;

    /// <summary>Bound <c>wl_pointer</c> proxy.</summary>
    private nint _pointerProxy;

    /// <summary>Active borderless hit-test classifier.</summary>
    private IWindowHitTestClassifier? _hitTestClassifier;

    /// <summary>Most recently requested pointer cursor shape.</summary>
    private PointerCursor _requestedCursor = PointerCursor.Arrow;

    /// <summary>Last pointer logical X coordinate.</summary>
    private double _logicalX;

    /// <summary>Last pointer logical Y coordinate.</summary>
    private double _logicalY;

    /// <summary>Whether the primary mouse button is currently pressed.</summary>
    private bool _primaryButtonHeld;

    /// <summary>Timestamp in milliseconds of the last button press.</summary>
    private long _lastClickMs;

    /// <summary>Physical X coordinate of the last button press.</summary>
    private int _lastClickX;

    /// <summary>Physical Y coordinate of the last button press.</summary>
    private int _lastClickY;

    /// <summary>Button pressed in the previous click.</summary>
    private PointerButton _lastClickButton;

    /// <summary>Consecutive click streak count (1..3).</summary>
    private int _clickCount;

    /// <summary>Whether high-resolution vertical scroll steps are buffered.</summary>
    private bool _hasPendingScrollV120;

    /// <summary>Whether high-resolution horizontal scroll steps are buffered.</summary>
    private bool _hasPendingScrollH120;

    /// <summary>Accumulated vertical scroll steps in 1/120th-tick units.</summary>
    private int _pendingScrollV120;

    /// <summary>Accumulated horizontal scroll steps in 1/120th-tick units.</summary>
    private int _pendingScrollH120;

    /// <summary>Accumulated legacy vertical scroll delta.</summary>
    private float _pendingScrollV;

    /// <summary>Accumulated legacy horizontal scroll delta.</summary>
    private float _pendingScrollH;

    /// <summary>Indicates whether pointer resources have been disposed.</summary>
    private bool _disposed;

    /// <summary>Binds <c>wl_pointer</c> on <paramref name="globals"/>'s seat.</summary>
    /// <param name="globals">Bound Wayland globals.</param>
    /// <param name="events">Event queue receiving pointer events.</param>
    /// <param name="windowHost">Host providing scale and interactive move/resize operations.</param>
    /// <param name="getModifiers">Delegate supplying current keyboard modifiers.</param>
    public WaylandPointer(
        WaylandGlobals globals,
        WaylandEventQueue events,
        IPointerWindowHost windowHost,
        Func<WindowKeyModifiers> getModifiers)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(windowHost);
        ArgumentNullException.ThrowIfNull(getModifiers);

        _events = events;
        _windowHost = windowHost;
        _getModifiers = getModifiers;
        _seatVersion = globals.SeatVersion;
        _selfHandle = GCHandle.Alloc(this);

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[1];
        args[0].O = 0;
        _pointerProxy = WaylandBindings.MarshalArgs(globals.Seat, 0u, WaylandProtocolTables.Instance.WlPointer, _seatVersion, 0u, args);
        if (_pointerProxy != 0)
        {
            _ = WaylandBindings.ProxyAddDispatcher(
                _pointerProxy,
                &PointerDispatcher,
                null,
                (void*)GCHandle.ToIntPtr(_selfHandle));
            _cursorController = new WaylandCursorController(globals.Compositor, globals.Shm, globals.CursorShapeManager, _pointerProxy);
        }
    }

    /// <summary>Most recent pointer input serial reported by the compositor.</summary>
    public uint LastInputSerial { get; private set; }

    /// <summary>Registers or clears the borderless hit-test classifier.</summary>
    /// <param name="classifier">Classifier instance, or <see langword="null"/> to disable.</param>
    public void SetHitTestClassifier(IWindowHitTestClassifier? classifier)
        => _hitTestClassifier = classifier;

    /// <summary>Requests a cursor shape change.</summary>
    /// <param name="cursor">Desired cursor shape.</param>
    /// <returns><see langword="true"/> if immediately applied to Wayland; otherwise <see langword="false"/>.</returns>
    public bool SetCursor(PointerCursor cursor)
    {
        _requestedCursor = cursor;
        return !_disposed && (_cursorController?.SetCursor(cursor) ?? false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _cursorController?.Dispose();
        Utf8Marshaler.DestroyProxy(ref _pointerProxy, releaseOpcode: 1u, hasDestructor: _seatVersion >= 3u);
        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Unmanaged Wayland callback dispatching <c>wl_pointer</c> events.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Pointer proxy handle.</param>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int PointerDispatcher(
        void* implementation,
        void* target,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (target == null || args == null)
        {
            return 0;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)target);
        if (userData == 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated || handle.Target is not WaylandPointer self || self._disposed)
        {
            return 0;
        }

        self.HandleEvent(opcode, args);
        return 0;
    }

    /// <summary>Processes a single <c>wl_pointer</c> protocol event.</summary>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="args">Wire arguments.</param>
    private void HandleEvent(uint opcode, WaylandBindings.WlArgument* args)
    {
        switch (opcode)
        {
            case 0u: // enter(serial, surface, sx, sy)
                uint enterSerial = args[0].U;
                LastInputSerial = enterSerial;
                _logicalX = WaylandBindings.FixedToDouble(args[2].F);
                _logicalY = WaylandBindings.FixedToDouble(args[3].F);
                _cursorController?.OnPointerEnter(enterSerial, _windowHost.DpiScale);
                _ = _cursorController?.SetCursor(_requestedCursor);
                _events.Enqueue(new WindowEvent.PointerEnter
                {
                    X = ScaleToPhysical(_logicalX),
                    Y = ScaleToPhysical(_logicalY),
                });
                break;

            case 1u: // leave
                _primaryButtonHeld = false;
                _events.Enqueue(new WindowEvent.PointerLeave());
                break;

            case 2u: // motion(time, sx, sy)
                _logicalX = WaylandBindings.FixedToDouble(args[1].F);
                _logicalY = WaylandBindings.FixedToDouble(args[2].F);
                _events.Enqueue(new WindowEvent.PointerMove
                {
                    X = ScaleToPhysical(_logicalX),
                    Y = ScaleToPhysical(_logicalY),
                    PrimaryButtonHeld = _primaryButtonHeld,
                });
                break;

            case 3u: // button(serial, time, button, state)
                HandleButton(args[0].U, args[2].U, args[3].U);
                break;

            case 4u: // axis(time, axis, value)
                double val = WaylandBindings.FixedToDouble(args[2].F);
                if (args[1].U == WaylandProtocolTables.AxisVerticalScroll)
                {
                    _pendingScrollV += (float)(-val / 15.0);
                }
                else if (args[1].U == WaylandProtocolTables.AxisHorizontalScroll)
                {
                    _pendingScrollH += (float)(val / 15.0);
                }

                if (_seatVersion < 5u)
                {
                    FlushPendingScroll();
                }

                break;

            case 5u: // frame
                FlushPendingScroll();
                break;

            case 9u: // axis_value120(axis, value120)
                if (args[0].U == WaylandProtocolTables.AxisVerticalScroll)
                {
                    _hasPendingScrollV120 = true;
                    _pendingScrollV120 += -args[1].I;
                }
                else if (args[0].U == WaylandProtocolTables.AxisHorizontalScroll)
                {
                    _hasPendingScrollH120 = true;
                    _pendingScrollH120 += args[1].I;
                }

                break;
        }
    }

    /// <summary>Handles pointer button press and release events, borderless drag/resize initiation, and multi-click counting.</summary>
    /// <param name="serial">Button event serial.</param>
    /// <param name="linuxButton">Linux evdev button code.</param>
    /// <param name="state">Button state (<c>1</c> pressed, <c>0</c> released).</param>
    private void HandleButton(uint serial, uint linuxButton, uint state)
    {
        LastInputSerial = serial;
        if (!TryMapButton(linuxButton, out PointerButton button))
        {
            return;
        }

        int physX = ScaleToPhysical(_logicalX);
        int physY = ScaleToPhysical(_logicalY);
        bool pressed = state == WaylandProtocolTables.ButtonStatePressed;

        if (button == PointerButton.Primary && pressed && !_windowHost.UseNativeFrame && _hitTestClassifier is { } classifier)
        {
            PixelPoint logicalPoint = new((int)Math.Round(_logicalX), (int)Math.Round(_logicalY));
            WindowHitRegion region = classifier.Classify(logicalPoint, _windowHost.LogicalSize);
            if (region == WindowHitRegion.Draggable)
            {
                _windowHost.StartInteractiveMove(serial);
                return;
            }

            if (region != WindowHitRegion.Normal)
            {
                _windowHost.StartInteractiveResize(serial, region);
                return;
            }
        }

        if (button == PointerButton.Primary)
        {
            _primaryButtonHeld = pressed;
        }

        if (pressed)
        {
            long nowMs = Environment.TickCount64;
            if (button == _lastClickButton
                && nowMs - _lastClickMs <= 400
                && Math.Abs(physX - _lastClickX) <= 6
                && Math.Abs(physY - _lastClickY) <= 6)
            {
                _clickCount = Math.Min(3, _clickCount + 1);
            }
            else
            {
                _clickCount = 1;
            }

            _lastClickMs = nowMs;
            _lastClickX = physX;
            _lastClickY = physY;
            _lastClickButton = button;

            _events.Enqueue(new WindowEvent.PointerButtonDown
            {
                X = physX,
                Y = physY,
                Button = button,
                ClickCount = _clickCount,
                Modifiers = _getModifiers(),
            });
        }
        else
        {
            _events.Enqueue(new WindowEvent.PointerButtonUp
            {
                X = physX,
                Y = physY,
                Button = button,
            });
        }
    }

    /// <summary>Emits a coalesced <see cref="WindowEvent.PointerWheel"/> event from buffered scroll deltas.</summary>
    private void FlushPendingScroll()
    {
        float dy = _hasPendingScrollV120 ? _pendingScrollV120 / 120.0f : _pendingScrollV;
        float dx = _hasPendingScrollH120 ? _pendingScrollH120 / 120.0f : _pendingScrollH;

        _hasPendingScrollV120 = false;
        _hasPendingScrollH120 = false;
        _pendingScrollV120 = 0;
        _pendingScrollH120 = 0;
        _pendingScrollV = 0f;
        _pendingScrollH = 0f;

        if (MathF.Abs(dy) < 0.001f && MathF.Abs(dx) < 0.001f)
        {
            return;
        }

        _events.Enqueue(new WindowEvent.PointerWheel
        {
            X = ScaleToPhysical(_logicalX),
            Y = ScaleToPhysical(_logicalY),
            DeltaY = dy,
            DeltaX = dx,
            Modifiers = _getModifiers(),
        });
    }

    /// <summary>Converts a logical compositor coordinate into physical framebuffer pixels.</summary>
    /// <param name="logicalCoord">Logical coordinate value.</param>
    /// <returns>Rounded physical pixel coordinate.</returns>
    private int ScaleToPhysical(double logicalCoord)
        => (int)MathF.Round((float)(logicalCoord * _windowHost.DpiScale));

    /// <summary>Maps a Linux evdev button code to a <see cref="PointerButton"/>.</summary>
    /// <param name="linuxButton">Raw Linux evdev button code.</param>
    /// <param name="button">Resolved logical button when recognized.</param>
    /// <returns><see langword="true"/> if mapped; otherwise <see langword="false"/>.</returns>
    private static bool TryMapButton(uint linuxButton, out PointerButton button)
    {
        switch (linuxButton)
        {
            case WaylandProtocolTables.BtnLeft:
                button = PointerButton.Primary;
                return true;
            case WaylandProtocolTables.BtnMiddle:
                button = PointerButton.Middle;
                return true;
            case WaylandProtocolTables.BtnRight:
                button = PointerButton.Secondary;
                return true;
            case WaylandProtocolTables.BtnSide:
                button = PointerButton.Back;
                return true;
            case WaylandProtocolTables.BtnExtra:
                button = PointerButton.Forward;
                return true;
            default:
                button = default;
                return false;
        }
    }
}
