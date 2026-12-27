using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Raster.Abstractions;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Coordinates <see cref="ShmBufferPool"/> slot acquisition, <c>wl_surface.frame</c> VSync pacing callbacks, and damage commits.
/// </summary>
internal sealed unsafe class FramePacer : IDisposable
{
    /// <summary>Active display connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Bound Wayland globals.</summary>
    private readonly WaylandGlobals _globals;

    /// <summary>Shared protocol interface table.</summary>
    private readonly WaylandProtocolTables _tables;

    /// <summary>Event queue woken when a compositor frame callback fires.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>Raster canvas bound to the active SHM backbuffer.</summary>
    private readonly IRasterCanvas _canvas;

    /// <summary>Target <c>wl_surface</c> proxy.</summary>
    private readonly nint _surface;

    /// <summary>Shared-memory backbuffer ring pool.</summary>
    private readonly ShmBufferPool _shmPool;

    /// <summary>Pinned handle passed as user data to frame callbacks.</summary>
    private GCHandle _selfHandle;

    /// <summary>Acquired <c>wl_buffer</c> proxy for the in-progress frame.</summary>
    private nint _currentWlBuffer;

    /// <summary>In-flight <c>wl_callback</c> proxy awaiting VSync completion.</summary>
    private nint _frameCallback;

    /// <summary>Current physical framebuffer size in pixels.</summary>
    private PixelSize _physicalSize;

    /// <summary>Indicates whether a backbuffer has been acquired for the current frame.</summary>
    private bool _framePrepared;

    /// <summary>Indicates whether the frame pacer has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a frame pacer for <paramref name="surface"/>.</summary>
    /// <param name="connection">Active Wayland connection.</param>
    /// <param name="globals">Bound Wayland globals.</param>
    /// <param name="tables">Protocol interface table.</param>
    /// <param name="events">Event queue woken on VSync callback completion.</param>
    /// <param name="canvas">Raster canvas receiving backbuffer bindings.</param>
    /// <param name="surface">Target <c>wl_surface</c> proxy.</param>
    public FramePacer(
        WaylandConnection connection,
        WaylandGlobals globals,
        WaylandProtocolTables tables,
        WaylandEventQueue events,
        IRasterCanvas canvas,
        nint surface)
    {
        _connection = connection;
        _globals = globals;
        _tables = tables;
        _events = events;
        _canvas = canvas;
        _surface = surface;
        _shmPool = new ShmBufferPool(globals.Shm);
        _selfHandle = GCHandle.Alloc(this);
    }

    /// <summary>Current physical framebuffer dimensions in pixels.</summary>
    public PixelSize PhysicalSize => _physicalSize;

    /// <summary>Indicates whether a <c>wl_surface.frame</c> VSync callback is still pending.</summary>
    public bool IsFramePending => _frameCallback != 0;

    /// <summary>Reallocates backbuffers for <paramref name="physicalSize"/> and binds the initial free slot.</summary>
    /// <param name="physicalSize">New physical dimensions in pixels.</param>
    public void Reallocate(PixelSize physicalSize)
    {
        if (_disposed)
        {
            return;
        }

        Utf8Marshaler.DestroyProxy(ref _frameCallback, releaseOpcode: 0u, hasDestructor: false);
        _physicalSize = physicalSize;
        _shmPool.EnsureSize(physicalSize.Width, physicalSize.Height);
        _framePrepared = false;
        _currentWlBuffer = 0;
        _ = TryAcquireAndBind();
    }

    /// <summary>Ensures a free backbuffer is acquired and bound to the raster canvas before drawing.</summary>
    public void PrepareFrame()
    {
        if (_disposed || (_framePrepared && _currentWlBuffer != 0))
        {
            return;
        }

        _connection.DispatchPending();
        if (TryAcquireAndBind())
        {
            return;
        }

        long deadlineMs = Environment.TickCount64 + 100;
        while (!_disposed && Environment.TickCount64 < deadlineMs)
        {
            _connection.PollDisplayOnce(timeoutMilliseconds: 8);
            if (TryAcquireAndBind())
            {
                return;
            }
        }
    }

    /// <summary>Attaches the rendered backbuffer, submits its damage region, requests a VSync callback, and commits <see cref="_surface"/>.</summary>
    /// <param name="logicalSize">Current logical window size in compositor points.</param>
    /// <param name="applyViewportOrScale">Delegate applying <c>wp_viewport</c> or integer buffer scale prior to commit.</param>
    public void CommitFrame(PixelSize logicalSize, Action applyViewportOrScale)
    {
        if (_disposed || _surface == 0 || !_framePrepared || _currentWlBuffer == 0)
        {
            return;
        }

        nint buffer = _currentWlBuffer;
        PixelRect damage = _canvas.ConsumeDamageRect();
        if (damage.IsEmpty)
        {
            damage = new PixelRect(0, 0, _physicalSize.Width, _physicalSize.Height);
        }

        applyViewportOrScale();

        if (_frameCallback == 0)
        {
            Span<WaylandBindings.WlArgument> frameArgs = stackalloc WaylandBindings.WlArgument[1];
            frameArgs[0].O = 0;
            _frameCallback = WaylandBindings.MarshalArgs(_surface, 3u, _tables.WlCallback, 1u, 0u, frameArgs);
            if (_frameCallback != 0)
            {
                _ = WaylandBindings.ProxyAddDispatcher(
                    _frameCallback,
                    &FrameCallbackDispatcher,
                    null,
                    (void*)GCHandle.ToIntPtr(_selfHandle));
            }
        }

        Span<WaylandBindings.WlArgument> attachArgs = stackalloc WaylandBindings.WlArgument[3];
        attachArgs[0].O = buffer;
        attachArgs[1].I = 0;
        attachArgs[2].I = 0;
        WaylandBindings.MarshalArgs(_surface, 1u, null, WaylandBindings.ProxyGetVersion(_surface), 0u, attachArgs);

        Span<WaylandBindings.WlArgument> dmgArgs = stackalloc WaylandBindings.WlArgument[4];
        if (_globals.CompositorVersion >= 4u)
        {
            dmgArgs[0].I = damage.X;
            dmgArgs[1].I = damage.Y;
            dmgArgs[2].I = damage.Width;
            dmgArgs[3].I = damage.Height;
            WaylandBindings.MarshalArgs(_surface, 9u, null, WaylandBindings.ProxyGetVersion(_surface), 0u, dmgArgs);
        }
        else
        {
            dmgArgs[0].I = 0;
            dmgArgs[1].I = 0;
            dmgArgs[2].I = logicalSize.Width;
            dmgArgs[3].I = logicalSize.Height;
            WaylandBindings.MarshalArgs(_surface, 2u, null, WaylandBindings.ProxyGetVersion(_surface), 0u, dmgArgs);
        }

        WaylandBindings.MarshalVoid(_surface, 6u);
        _shmPool.MarkCurrentBusy();
        _framePrepared = false;
        _currentWlBuffer = 0;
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
        Utf8Marshaler.DestroyProxy(ref _frameCallback, releaseOpcode: 0u, hasDestructor: false);
        _shmPool.Dispose();
        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Acquires a free SHM backbuffer and binds it to <see cref="_canvas"/>.</summary>
    /// <returns><see langword="true"/> when a buffer was acquired and bound; otherwise <see langword="false"/>.</returns>
    private bool TryAcquireAndBind()
    {
        if (_shmPool.TryAcquireFreeBackBuffer(out nint wlBuffer, out nint pixels, out int stride))
        {
            _currentWlBuffer = wlBuffer;
            _framePrepared = true;
            _canvas.BindUnmanagedBuffer(pixels, _physicalSize.Width, _physicalSize.Height, stride);
            return true;
        }

        return false;
    }

    /// <summary>Unmanaged Wayland callback completing an in-flight <c>wl_surface.frame</c> VSync callback.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Callback proxy handle.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = done).</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire arguments.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int FrameCallbackDispatcher(
        void* implementation,
        void* target,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (opcode != 0u || target == null)
        {
            return 0;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)target);
        if (userData == 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated || handle.Target is not FramePacer self || self._disposed)
        {
            return 0;
        }

        nint callbackProxy = (nint)target;
        if (self._frameCallback == callbackProxy)
        {
            self._frameCallback = 0;
        }

        WaylandBindings.ProxyDestroy(callbackProxy);
        self._events.Enqueue(new WindowEvent.Wakeup());
        return 0;
    }
}
