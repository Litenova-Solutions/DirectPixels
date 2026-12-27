using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Manages <c>wl_surface</c>, <c>xdg_wm_base</c>, <c>xdg_surface</c>, <c>xdg_toplevel</c>, and optional <c>zxdg_toplevel_decoration_v1</c>.
/// </summary>
internal sealed unsafe class XdgShellWindow : IDisposable
{
    /// <summary>Dispatcher tag for <c>xdg_wm_base</c>.</summary>
    private const int TargetXdgWmBase = 1;

    /// <summary>Dispatcher tag for <c>xdg_surface</c>.</summary>
    private const int TargetXdgSurface = 2;

    /// <summary>Dispatcher tag for <c>xdg_toplevel</c>.</summary>
    private const int TargetXdgToplevel = 3;

    /// <summary>Dispatcher tag for <c>zxdg_toplevel_decoration_v1</c>.</summary>
    private const int TargetDecoration = 4;

    /// <summary>Active display connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Bound Wayland globals.</summary>
    private readonly WaylandGlobals _globals;

    /// <summary>Event queue receiving close and state-change events.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>Callback invoked when post-initial configure completes.</summary>
    private readonly Action<bool> _onConfigured;

    /// <summary>Pinned handle passed to Wayland shell dispatchers.</summary>
    private GCHandle _selfHandle;

    /// <summary>Window <c>wl_surface</c> proxy.</summary>
    private nint _surface;

    /// <summary>Window <c>xdg_surface</c> proxy.</summary>
    private nint _xdgSurface;

    /// <summary>Window <c>xdg_toplevel</c> proxy.</summary>
    private nint _xdgToplevel;

    /// <summary>Optional <c>zxdg_toplevel_decoration_v1</c> proxy.</summary>
    private nint _decoration;

    /// <summary>Current logical window width in compositor points.</summary>
    private int _logicalWidth;

    /// <summary>Current logical window height in compositor points.</summary>
    private int _logicalHeight;

    /// <summary>Pending configured logical width awaiting <c>xdg_surface.configure</c>.</summary>
    private int _pendingConfigureWidth;

    /// <summary>Pending configured logical height awaiting <c>xdg_surface.configure</c>.</summary>
    private int _pendingConfigureHeight;

    /// <summary>Pending presentation state parsed from <c>xdg_toplevel.configure</c>.</summary>
    private WindowState _pendingState = WindowState.Normal;

    /// <summary>Active committed window presentation state.</summary>
    private WindowState _state = WindowState.Normal;

    /// <summary>Indicates whether the initial configure handshake has completed.</summary>
    private bool _initialConfigured;

    /// <summary>Whether server-side compositor decorations are currently requested.</summary>
    private bool _useNativeFrame;

    /// <summary>Indicates whether shell proxies have been disposed.</summary>
    private bool _disposed;

    /// <summary>Creates the Wayland surface, <c>xdg_toplevel</c>, and optional server-side decoration object.</summary>
    /// <param name="connection">Active display connection.</param>
    /// <param name="globals">Bound Wayland globals.</param>
    /// <param name="tables">Protocol interface table.</param>
    /// <param name="events">Event queue receiving lifecycle events.</param>
    /// <param name="options">Initial window options.</param>
    /// <param name="onConfigured">Callback invoked when subsequent configure cycles complete.</param>
    public XdgShellWindow(
        WaylandConnection connection,
        WaylandGlobals globals,
        WaylandProtocolTables tables,
        WaylandEventQueue events,
        WindowOptions options,
        Action<bool> onConfigured)
    {
        _connection = connection;
        _globals = globals;
        _events = events;
        _onConfigured = onConfigured;
        _logicalWidth = Math.Max(options.MinWidth, options.LogicalWidth);
        _logicalHeight = Math.Max(options.MinHeight, options.LogicalHeight);
        _useNativeFrame = options.UseNativeFrame;
        _selfHandle = GCHandle.Alloc(this);

        AttachDispatcher(_globals.XdgWmBase, TargetXdgWmBase);

        Span<WaylandBindings.WlArgument> surfArgs = stackalloc WaylandBindings.WlArgument[1];
        surfArgs[0].O = 0;
        _surface = WaylandBindings.MarshalArgs(_globals.Compositor, 0u, tables.WlSurface, _globals.CompositorVersion, 0u, surfArgs);

        Span<WaylandBindings.WlArgument> xdgSurfArgs = stackalloc WaylandBindings.WlArgument[2];
        xdgSurfArgs[0].O = 0;
        xdgSurfArgs[1].O = _surface;
        _xdgSurface = WaylandBindings.MarshalArgs(_globals.XdgWmBase, 2u, tables.XdgSurface, _globals.XdgWmBaseVersion, 0u, xdgSurfArgs);
        AttachDispatcher(_xdgSurface, TargetXdgSurface);

        Span<WaylandBindings.WlArgument> tlArgs = stackalloc WaylandBindings.WlArgument[1];
        tlArgs[0].O = 0;
        _xdgToplevel = WaylandBindings.MarshalArgs(_xdgSurface, 1u, tables.XdgToplevel, _globals.XdgWmBaseVersion, 0u, tlArgs);
        AttachDispatcher(_xdgToplevel, TargetXdgToplevel);

        Utf8Marshaler.MarshalStringRequest(_xdgToplevel, 2u, options.Title);
        Utf8Marshaler.MarshalStringRequest(_xdgToplevel, 3u, options.AppId);

        Span<WaylandBindings.WlArgument> minArgs = stackalloc WaylandBindings.WlArgument[2];
        minArgs[0].I = options.MinWidth;
        minArgs[1].I = options.MinHeight;
        WaylandBindings.MarshalArgs(_xdgToplevel, 8u, null, _globals.XdgWmBaseVersion, 0u, minArgs);

        if (_globals.DecorationManager != 0)
        {
            Span<WaylandBindings.WlArgument> decArgs = stackalloc WaylandBindings.WlArgument[2];
            decArgs[0].O = 0;
            decArgs[1].O = _xdgToplevel;
            _decoration = WaylandBindings.MarshalArgs(_globals.DecorationManager, 1u, tables.ZxdgToplevelDecorationV1, 1u, 0u, decArgs);
            if (_decoration != 0)
            {
                AttachDispatcher(_decoration, TargetDecoration);
                SetDecorationMode(_useNativeFrame);
            }
        }
    }

    /// <summary>Underlying <c>wl_surface</c> proxy.</summary>
    public nint Surface => _surface;

    /// <summary>Current logical window size in compositor points.</summary>
    public PixelSize LogicalSize => new(_logicalWidth, _logicalHeight);

    /// <summary>Current committed window presentation state.</summary>
    public WindowState State => _state;

    /// <summary>Indicates whether the window currently uses server-side compositor decorations.</summary>
    public bool UseNativeFrame => _useNativeFrame;

    /// <summary>Commits an initial bufferless surface and waits for the compositor's initial configure ack.</summary>
    public void CommitInitialEmptySurface()
    {
        WaylandBindings.MarshalVoid(_surface, 6u);
        _ = _connection.Roundtrip();

        int attempts = 0;
        while (!_initialConfigured && attempts < 10)
        {
            attempts++;
            if (_connection.Dispatch() < 0)
            {
                break;
            }
        }
    }

    /// <summary>Updates the compositor window title.</summary>
    /// <param name="title">New title text.</param>
    public void SetTitle(string title)
    {
        if (_disposed || _xdgToplevel == 0)
        {
            return;
        }

        Utf8Marshaler.MarshalStringRequest(_xdgToplevel, 2u, title);
        _connection.Flush();
    }

    /// <summary>Requests server-side or client-side decorations when supported by the compositor.</summary>
    /// <param name="useNativeFrame"><see langword="true"/> for server-side frame; <see langword="false"/> for borderless chrome.</param>
    public void SetNativeFrame(bool useNativeFrame)
    {
        _useNativeFrame = useNativeFrame;
        if (_disposed || _decoration == 0)
        {
            return;
        }

        SetDecorationMode(useNativeFrame);
        WaylandBindings.MarshalVoid(_surface, 6u);
        _connection.Flush();
    }

    /// <summary>Requests that the compositor minimize the window.</summary>
    public void Minimize()
    {
        if (_disposed || _xdgToplevel == 0)
        {
            return;
        }

        WaylandBindings.MarshalVoid(_xdgToplevel, 13u);
        _connection.Flush();
    }

    /// <summary>Toggles maximized state with the compositor.</summary>
    public void ToggleMaximize()
    {
        if (_disposed || _xdgToplevel == 0)
        {
            return;
        }

        WaylandBindings.MarshalVoid(_xdgToplevel, _state == WindowState.Maximized ? 10u : 9u);
        _connection.Flush();
    }

    /// <summary>Initiates a native compositor interactive move gesture.</summary>
    /// <param name="serial">Pointer button press serial.</param>
    public void StartInteractiveMove(uint serial)
    {
        if (_disposed || _xdgToplevel == 0 || _globals.Seat == 0)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[2];
        args[0].O = _globals.Seat;
        args[1].U = serial;
        WaylandBindings.MarshalArgs(_xdgToplevel, 5u, null, _globals.XdgWmBaseVersion, 0u, args);
        _connection.Flush();
    }

    /// <summary>Initiates a native compositor interactive edge or corner resize gesture.</summary>
    /// <param name="serial">Pointer button press serial.</param>
    /// <param name="region">Classified resize grip region.</param>
    public void StartInteractiveResize(uint serial, WindowHitRegion region)
    {
        uint edges = MapResizeEdge(region);
        if (_disposed || _xdgToplevel == 0 || _globals.Seat == 0 || edges == WaylandProtocolTables.XdgToplevelResizeEdgeNone)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[3];
        args[0].O = _globals.Seat;
        args[1].U = serial;
        args[2].U = edges;
        WaylandBindings.MarshalArgs(_xdgToplevel, 6u, null, _globals.XdgWmBaseVersion, 0u, args);
        _connection.Flush();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Utf8Marshaler.DestroyProxy(ref _decoration, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _xdgToplevel, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _xdgSurface, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _surface, releaseOpcode: 0u, hasDestructor: true);
        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Sends <c>zxdg_toplevel_decoration_v1.set_mode</c>.</summary>
    /// <param name="useNativeFrame">Requested frame mode.</param>
    private void SetDecorationMode(bool useNativeFrame)
    {
        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[1];
        args[0].U = useNativeFrame
            ? WaylandProtocolTables.ZxdgDecorationModeServerSide
            : WaylandProtocolTables.ZxdgDecorationModeClientSide;
        WaylandBindings.MarshalArgs(_decoration, 1u, null, WaylandBindings.ProxyGetVersion(_decoration), 0u, args);
    }

    /// <summary>Attaches <see cref="ShellDispatcher"/> to a shell proxy with an identifying tag.</summary>
    /// <param name="proxy">Target shell proxy.</param>
    /// <param name="targetTag">Integer target discriminator.</param>
    private void AttachDispatcher(nint proxy, int targetTag)
    {
        _ = WaylandBindings.ProxyAddDispatcher(
            proxy,
            &ShellDispatcher,
            (void*)(nint)targetTag,
            (void*)GCHandle.ToIntPtr(_selfHandle));
    }

    /// <summary>Unmanaged Wayland callback routing <c>xdg_wm_base</c>, <c>xdg_surface</c>, and <c>xdg_toplevel</c> events.</summary>
    /// <param name="implementation">Encoded target tag.</param>
    /// <param name="target">Source proxy pointer.</param>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire arguments.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int ShellDispatcher(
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
        if (!handle.IsAllocated || handle.Target is not XdgShellWindow self || self._disposed)
        {
            return 0;
        }

        switch ((int)(nint)implementation)
        {
            case TargetXdgWmBase when opcode == 0u:
                Span<WaylandBindings.WlArgument> pongArgs = stackalloc WaylandBindings.WlArgument[1];
                pongArgs[0].U = args[0].U;
                WaylandBindings.MarshalArgs(self._globals.XdgWmBase, 3u, null, self._globals.XdgWmBaseVersion, 0u, pongArgs);
                self._connection.Flush();
                break;

            case TargetXdgToplevel:
                self.HandleToplevelEvent(opcode, args);
                break;

            case TargetXdgSurface:
                self.HandleXdgSurfaceEvent(opcode, args);
                break;
        }

        return 0;
    }

    /// <summary>Parses <c>xdg_toplevel.configure</c> and <c>xdg_toplevel.close</c> events.</summary>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="args">Wire arguments.</param>
    private void HandleToplevelEvent(uint opcode, WaylandBindings.WlArgument* args)
    {
        if (opcode == 0u)
        {
            _pendingConfigureWidth = args[0].I;
            _pendingConfigureHeight = args[1].I;
            WindowState nextState = WindowState.Normal;
            WaylandBindings.WlArray* states = args[2].A;
            if (states is not null && states->Data is not null && states->Size >= 4)
            {
                int count = (int)(states->Size / 4);
                uint* statePtr = (uint*)states->Data;
                for (int i = 0; i < count; i++)
                {
                    if (statePtr[i] == WaylandProtocolTables.XdgToplevelStateFullscreen)
                    {
                        nextState = WindowState.Fullscreen;
                        break;
                    }

                    if (statePtr[i] == WaylandProtocolTables.XdgToplevelStateMaximized)
                    {
                        nextState = WindowState.Maximized;
                    }
                }
            }

            _pendingState = nextState;
        }
        else if (opcode == 1u)
        {
            _events.Enqueue(new WindowEvent.CloseRequested());
        }
    }

    /// <summary>Acknowledges <c>xdg_surface.configure</c>, commits updated geometry/state, and notifies the window host.</summary>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="args">Wire arguments containing the configure serial.</param>
    private void HandleXdgSurfaceEvent(uint opcode, WaylandBindings.WlArgument* args)
    {
        if (opcode != 0u)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> ackArgs = stackalloc WaylandBindings.WlArgument[1];
        ackArgs[0].U = args[0].U;
        WaylandBindings.MarshalArgs(_xdgSurface, 4u, null, _globals.XdgWmBaseVersion, 0u, ackArgs);

        WindowState previousState = _state;
        _state = _pendingState;
        int nextW = _pendingConfigureWidth > 0 ? _pendingConfigureWidth : _logicalWidth;
        int nextH = _pendingConfigureHeight > 0 ? _pendingConfigureHeight : _logicalHeight;
        bool sizeChanged = nextW != _logicalWidth || nextH != _logicalHeight;
        _logicalWidth = Math.Max(1, nextW);
        _logicalHeight = Math.Max(1, nextH);

        bool wasConfigured = _initialConfigured;
        _initialConfigured = true;
        if (wasConfigured)
        {
            if (_state != previousState)
            {
                _events.Enqueue(new WindowEvent.StateChanged { State = _state });
            }

            _onConfigured(sizeChanged);
        }
    }

    /// <summary>Maps a <see cref="WindowHitRegion"/> to an <c>xdg_toplevel_resize_edge</c> bitmask.</summary>
    /// <param name="region">Hit-tested border region.</param>
    /// <returns>Wayland resize edge constant.</returns>
    private static uint MapResizeEdge(WindowHitRegion region) => region switch
    {
        WindowHitRegion.ResizeTop => WaylandProtocolTables.XdgToplevelResizeEdgeTop,
        WindowHitRegion.ResizeBottom => WaylandProtocolTables.XdgToplevelResizeEdgeBottom,
        WindowHitRegion.ResizeLeft => WaylandProtocolTables.XdgToplevelResizeEdgeLeft,
        WindowHitRegion.ResizeRight => WaylandProtocolTables.XdgToplevelResizeEdgeRight,
        WindowHitRegion.ResizeTopLeft => WaylandProtocolTables.XdgToplevelResizeEdgeTopLeft,
        WindowHitRegion.ResizeTopRight => WaylandProtocolTables.XdgToplevelResizeEdgeTopRight,
        WindowHitRegion.ResizeBottomLeft => WaylandProtocolTables.XdgToplevelResizeEdgeBottomLeft,
        WindowHitRegion.ResizeBottomRight => WaylandProtocolTables.XdgToplevelResizeEdgeBottomRight,
        _ => WaylandProtocolTables.XdgToplevelResizeEdgeNone,
    };
}
