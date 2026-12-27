using DirectPixels.Abstractions.Input;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Applies pointer cursor shapes via <c>wp_cursor_shape_device_v1</c> when supported, falling back to <c>libwayland-cursor</c> themes.
/// </summary>
internal sealed unsafe class WaylandCursorController : IDisposable
{
    /// <summary>XCursor fallback names for <see cref="PointerCursor.Arrow"/>.</summary>
    private static readonly string[] ArrowNames = ["left_ptr", "default"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.IBeam"/>.</summary>
    private static readonly string[] IBeamNames = ["xterm", "text"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.Hand"/>.</summary>
    private static readonly string[] HandNames = ["hand2", "pointer"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.ResizeHorizontal"/>.</summary>
    private static readonly string[] ResizeHorizontalNames = ["ew-resize", "sb_h_double_arrow"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.ResizeVertical"/>.</summary>
    private static readonly string[] ResizeVerticalNames = ["ns-resize", "sb_v_double_arrow"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.ResizeTopLeftBottomRight"/>.</summary>
    private static readonly string[] ResizeNwseNames = ["nwse-resize"];

    /// <summary>XCursor fallback names for <see cref="PointerCursor.ResizeTopRightBottomLeft"/>.</summary>
    private static readonly string[] ResizeNeswNames = ["nesw-resize"];

    /// <summary>Bound <c>wl_compositor</c> proxy.</summary>
    private readonly nint _compositor;

    /// <summary>Bound <c>wl_shm</c> proxy.</summary>
    private readonly nint _shm;

    /// <summary>Optional <c>wp_cursor_shape_manager_v1</c> proxy.</summary>
    private readonly nint _cursorShapeManager;

    /// <summary>Owning <c>wl_pointer</c> proxy.</summary>
    private readonly nint _pointer;

    /// <summary>Lazily created <c>wp_cursor_shape_device_v1</c> proxy.</summary>
    private nint _shapeDevice;

    /// <summary>Fallback loaded XCursor theme handle.</summary>
    private nint _cursorTheme;

    /// <summary>Nominal pixel size of <see cref="_cursorTheme"/>.</summary>
    private int _cursorThemeSize;

    /// <summary>Fallback <c>wl_surface</c> carrying the cursor bitmap.</summary>
    private nint _cursorSurface;

    /// <summary>Last requested cursor shape.</summary>
    private PointerCursor _currentCursor = PointerCursor.Arrow;

    /// <summary>Serial of the most recent <c>wl_pointer.enter</c> event.</summary>
    private uint _lastEnterSerial;

    /// <summary>Serial for which <see cref="_currentCursor"/> has already been applied.</summary>
    private uint _appliedForSerial;

    /// <summary>Current DPI scale used to size fallback cursor themes.</summary>
    private float _dpiScale = 1.0f;

    /// <summary>Indicates whether cursor resources have been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a cursor controller for <paramref name="pointer"/>.</summary>
    /// <param name="compositor">Bound <c>wl_compositor</c> proxy.</param>
    /// <param name="shm">Bound <c>wl_shm</c> proxy.</param>
    /// <param name="cursorShapeManager">Optional <c>wp_cursor_shape_manager_v1</c> proxy.</param>
    /// <param name="pointer">Bound <c>wl_pointer</c> proxy.</param>
    public WaylandCursorController(nint compositor, nint shm, nint cursorShapeManager, nint pointer)
    {
        _compositor = compositor;
        _shm = shm;
        _cursorShapeManager = cursorShapeManager;
        _pointer = pointer;
    }

    /// <summary>Updates enter serial and DPI scale when the pointer enters the window surface.</summary>
    /// <param name="serial">Pointer enter serial.</param>
    /// <param name="dpiScale">Current window DPI scale.</param>
    public void OnPointerEnter(uint serial, float dpiScale)
    {
        _lastEnterSerial = serial;
        if (dpiScale > 0.1f && dpiScale != _dpiScale)
        {
            _dpiScale = dpiScale;
            _appliedForSerial = 0u;
        }

        if (!_disposed)
        {
            _ = SetCursor(_currentCursor);
        }
    }

    /// <summary>Applies <paramref name="cursor"/> to the Wayland pointer if an enter serial is active.</summary>
    /// <param name="cursor">Desired cursor shape.</param>
    /// <returns><see langword="true"/> if a protocol update was marshaled; otherwise <see langword="false"/>.</returns>
    public bool SetCursor(PointerCursor cursor)
    {
        if (_disposed)
        {
            return false;
        }

        if (cursor == _currentCursor && _appliedForSerial == _lastEnterSerial)
        {
            return false;
        }

        _currentCursor = cursor;
        if (_lastEnterSerial == 0u || _pointer == 0)
        {
            return false;
        }

        EnsureShapeDevice();
        if (_shapeDevice != 0)
        {
            Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[2];
            args[0].U = _lastEnterSerial;
            args[1].U = MapShape(cursor);
            WaylandBindings.MarshalArgs(_shapeDevice, 1u, null, WaylandBindings.ProxyGetVersion(_shapeDevice), 0u, args);
            _appliedForSerial = _lastEnterSerial;
            return true;
        }

        if (ApplyFallbackCursor(cursor))
        {
            _appliedForSerial = _lastEnterSerial;
            return true;
        }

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
        Utf8Marshaler.DestroyProxy(ref _shapeDevice, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _cursorSurface, releaseOpcode: 0u, hasDestructor: true);

        if (_cursorTheme != 0)
        {
            WaylandCursorBindings.ThemeDestroy(_cursorTheme);
            _cursorTheme = 0;
            _cursorThemeSize = 0;
        }

        _lastEnterSerial = 0u;
        _appliedForSerial = 0u;
    }

    /// <summary>Lazily binds <c>wp_cursor_shape_device_v1</c> when the compositor supports cursor shapes.</summary>
    private void EnsureShapeDevice()
    {
        if (_shapeDevice != 0 || _cursorShapeManager == 0 || _pointer == 0)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[2];
        args[0].O = 0;
        args[1].O = _pointer;
        _shapeDevice = WaylandBindings.MarshalArgs(
            _cursorShapeManager,
            1u,
            WaylandProtocolTables.Instance.WpCursorShapeDeviceV1,
            WaylandBindings.ProxyGetVersion(_cursorShapeManager),
            0u,
            args);
    }

    /// <summary>Applies a bitmap cursor loaded via <c>libwayland-cursor</c> when server cursor shapes are unavailable.</summary>
    /// <param name="cursor">Desired cursor shape.</param>
    /// <returns><see langword="true"/> on success; otherwise <see langword="false"/>.</returns>
    private bool ApplyFallbackCursor(PointerCursor cursor)
    {
        if (_compositor == 0 || _shm == 0 || !WaylandCursorBindings.TryEnsureLoaded())
        {
            return false;
        }

        int scaleInt = Math.Max(1, (int)MathF.Round(_dpiScale));
        int themeSize = 24 * scaleInt;
        if (_cursorTheme == 0 || _cursorThemeSize != themeSize)
        {
            if (_cursorTheme != 0)
            {
                WaylandCursorBindings.ThemeDestroy(_cursorTheme);
                _cursorTheme = 0;
                _cursorThemeSize = 0;
            }

            Utf8Marshaler.DestroyProxy(ref _cursorSurface, releaseOpcode: 0u, hasDestructor: true);
            _cursorTheme = WaylandCursorBindings.ThemeLoad(null, themeSize, _shm);
            _cursorThemeSize = themeSize;
            if (_cursorTheme == 0)
            {
                return false;
            }
        }

        if (_cursorSurface == 0)
        {
            Span<WaylandBindings.WlArgument> surfArgs = stackalloc WaylandBindings.WlArgument[1];
            surfArgs[0].O = 0;
            _cursorSurface = WaylandBindings.MarshalArgs(
                _compositor,
                0u,
                WaylandProtocolTables.Instance.WlSurface,
                WaylandBindings.ProxyGetVersion(_compositor),
                0u,
                surfArgs);
            if (_cursorSurface == 0)
            {
                return false;
            }
        }

        WaylandCursorBindings.WlCursor* wlCursor = null;
        foreach (string name in GetFallbackNames(cursor))
        {
            wlCursor = WaylandCursorBindings.ThemeGetCursor(_cursorTheme, name);
            if (wlCursor != null)
            {
                break;
            }
        }

        if (wlCursor == null || wlCursor->ImageCount == 0u || wlCursor->Images == null)
        {
            return false;
        }

        WaylandCursorBindings.WlCursorImage* image = wlCursor->Images[0];
        if (image == null)
        {
            return false;
        }

        nint buffer = WaylandCursorBindings.ImageGetBuffer(image);
        if (buffer == 0)
        {
            return false;
        }

        Span<WaylandBindings.WlArgument> attachArgs = stackalloc WaylandBindings.WlArgument[3];
        attachArgs[0].O = buffer;
        attachArgs[1].I = 0;
        attachArgs[2].I = 0;
        WaylandBindings.MarshalArgs(_cursorSurface, 1u, null, WaylandBindings.ProxyGetVersion(_cursorSurface), 0u, attachArgs);
        WaylandBindings.MarshalVoid(_cursorSurface, 6u, 0u);

        Span<WaylandBindings.WlArgument> setCursorArgs = stackalloc WaylandBindings.WlArgument[4];
        setCursorArgs[0].U = _lastEnterSerial;
        setCursorArgs[1].O = _cursorSurface;
        setCursorArgs[2].I = (int)image->HotspotX;
        setCursorArgs[3].I = (int)image->HotspotY;
        WaylandBindings.MarshalArgs(_pointer, 0u, null, WaylandBindings.ProxyGetVersion(_pointer), 0u, setCursorArgs);
        return true;
    }

    /// <summary>Maps a <see cref="PointerCursor"/> to a <c>wp_cursor_shape_device_v1</c> enum value.</summary>
    /// <param name="cursor">Logical cursor shape.</param>
    /// <returns>Wayland cursor shape constant.</returns>
    private static uint MapShape(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Hand => WaylandProtocolTables.CursorShapePointer,
        PointerCursor.IBeam => WaylandProtocolTables.CursorShapeText,
        PointerCursor.ResizeHorizontal => WaylandProtocolTables.CursorShapeEwResize,
        PointerCursor.ResizeVertical => WaylandProtocolTables.CursorShapeNsResize,
        PointerCursor.ResizeTopRightBottomLeft => WaylandProtocolTables.CursorShapeNeswResize,
        PointerCursor.ResizeTopLeftBottomRight => WaylandProtocolTables.CursorShapeNwseResize,
        _ => WaylandProtocolTables.CursorShapeDefault,
    };

    /// <summary>Returns ordered XCursor fallback names for <paramref name="cursor"/>.</summary>
    /// <param name="cursor">Logical cursor shape.</param>
    /// <returns>Candidate cursor theme names.</returns>
    private static string[] GetFallbackNames(PointerCursor cursor) => cursor switch
    {
        PointerCursor.IBeam => IBeamNames,
        PointerCursor.Hand => HandNames,
        PointerCursor.ResizeHorizontal => ResizeHorizontalNames,
        PointerCursor.ResizeVertical => ResizeVerticalNames,
        PointerCursor.ResizeTopLeftBottomRight => ResizeNwseNames,
        PointerCursor.ResizeTopRightBottomLeft => ResizeNeswNames,
        _ => ArrowNames,
    };
}
