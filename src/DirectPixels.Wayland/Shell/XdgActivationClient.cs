using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Requests compositor window activation or user attention using the <c>xdg_activation_v1</c> Wayland extension.
/// </summary>
internal sealed unsafe class XdgActivationClient : IDisposable
{
    /// <summary>Active display connection for flushing activation requests.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Bound Wayland globals.</summary>
    private readonly WaylandGlobals _globals;

    /// <summary>Shared protocol interface table.</summary>
    private readonly WaylandProtocolTables _tables;

    /// <summary>Target window <c>wl_surface</c> proxy.</summary>
    private readonly nint _surface;

    /// <summary>Desktop application ID associated with the window.</summary>
    private readonly string _appId;

    /// <summary>Pinned handle passed to token completion callbacks.</summary>
    private GCHandle _selfHandle;

    /// <summary>In-flight <c>xdg_activation_token_v1</c> proxy awaiting <c>done</c>.</summary>
    private nint _pendingToken;

    /// <summary>Indicates whether the activation client has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes an activation client for <paramref name="surface"/>.</summary>
    /// <param name="connection">Active display connection.</param>
    /// <param name="globals">Bound Wayland globals.</param>
    /// <param name="tables">Protocol interface table.</param>
    /// <param name="surface">Target window surface proxy.</param>
    /// <param name="appId">Application identifier.</param>
    public XdgActivationClient(
        WaylandConnection connection,
        WaylandGlobals globals,
        WaylandProtocolTables tables,
        nint surface,
        string appId)
    {
        _connection = connection;
        _globals = globals;
        _tables = tables;
        _surface = surface;
        _appId = appId;
        _selfHandle = GCHandle.Alloc(this);
    }

    /// <summary>Requests a fresh activation token and activates <see cref="_surface"/> once the compositor issues the token.</summary>
    /// <param name="serial">Recent seat input serial, or <c>0</c> for urgent/attention requests.</param>
    public void RequestActivation(uint serial)
    {
        if (_disposed || _globals.ActivationManager == 0 || _surface == 0)
        {
            return;
        }

        Utf8Marshaler.DestroyProxy(ref _pendingToken, releaseOpcode: 4u, hasDestructor: true);

        Span<WaylandBindings.WlArgument> tokenArgs = stackalloc WaylandBindings.WlArgument[1];
        tokenArgs[0].O = 0;
        nint token = WaylandBindings.MarshalArgs(_globals.ActivationManager, 1u, _tables.XdgActivationTokenV1, 1u, 0u, tokenArgs);
        if (token == 0)
        {
            return;
        }

        _pendingToken = token;
        _ = WaylandBindings.ProxyAddDispatcher(token, &TokenDispatcher, null, (void*)GCHandle.ToIntPtr(_selfHandle));

        if (serial != 0u && _globals.Seat != 0)
        {
            Span<WaylandBindings.WlArgument> serialArgs = stackalloc WaylandBindings.WlArgument[2];
            serialArgs[0].U = serial;
            serialArgs[1].O = _globals.Seat;
            WaylandBindings.MarshalArgs(token, 0u, null, 1u, 0u, serialArgs);
        }

        Utf8Marshaler.MarshalStringRequest(token, 1u, _appId);

        Span<WaylandBindings.WlArgument> surfArgs = stackalloc WaylandBindings.WlArgument[1];
        surfArgs[0].O = _surface;
        WaylandBindings.MarshalArgs(token, 2u, null, 1u, 0u, surfArgs);

        WaylandBindings.MarshalVoid(token, 3u);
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
        Utf8Marshaler.DestroyProxy(ref _pendingToken, releaseOpcode: 4u, hasDestructor: true);
        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Unmanaged callback receiving the compositor-issued activation token string and activating <see cref="_surface"/>.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Token proxy pointer.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = done).</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire argument array containing the token string.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int TokenDispatcher(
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
        if (!handle.IsAllocated || handle.Target is not XdgActivationClient self || self._disposed)
        {
            return 0;
        }

        string? tokenString = Marshal.PtrToStringUTF8((nint)args[0].S);
        nint proxy = (nint)target;
        if (self._pendingToken == proxy)
        {
            self._pendingToken = 0;
        }

        Utf8Marshaler.DestroyProxy(ref proxy, releaseOpcode: 4u, hasDestructor: true);

        if (!string.IsNullOrEmpty(tokenString) && self._globals.ActivationManager != 0 && self._surface != 0)
        {
            byte* utf8 = Utf8Marshaler.AllocNullTerminated(tokenString);
            try
            {
                Span<WaylandBindings.WlArgument> actArgs = stackalloc WaylandBindings.WlArgument[2];
                actArgs[0].S = utf8;
                actArgs[1].O = self._surface;
                WaylandBindings.MarshalArgs(self._globals.ActivationManager, 2u, null, 1u, 0u, actArgs);
                self._connection.Flush();
            }
            finally
            {
                Utf8Marshaler.Free(utf8);
            }
        }

        return 0;
    }
}
