using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Connection;

/// <summary>
///     Binds required and optional Wayland compositor globals via <c>wl_registry</c> and owns their proxy lifetimes.
/// </summary>
internal sealed unsafe class WaylandGlobals : IDisposable
{
    /// <summary>Shared unmanaged Wayland interface table.</summary>
    private readonly WaylandProtocolTables _tables;

    /// <summary>Pinned handle passed as user data to the registry dispatcher.</summary>
    private GCHandle _selfHandle;

    /// <summary>Bound <c>wl_registry</c> proxy.</summary>
    private nint _registry;

    /// <summary>Bound <c>wl_compositor</c> proxy.</summary>
    private nint _compositor;

    /// <summary>Bound <c>wl_shm</c> proxy.</summary>
    private nint _shm;

    /// <summary>Bound <c>wl_seat</c> proxy.</summary>
    private nint _seat;

    /// <summary>Bound <c>wl_data_device_manager</c> proxy.</summary>
    private nint _dataDeviceManager;

    /// <summary>Bound <c>xdg_wm_base</c> proxy.</summary>
    private nint _xdgWmBase;

    /// <summary>Bound <c>zxdg_decoration_manager_v1</c> proxy.</summary>
    private nint _decorationManager;

    /// <summary>Bound <c>wp_fractional_scale_manager_v1</c> proxy.</summary>
    private nint _fractionalScaleManager;

    /// <summary>Bound <c>wp_viewporter</c> proxy.</summary>
    private nint _viewporter;

    /// <summary>Bound <c>wp_cursor_shape_manager_v1</c> proxy.</summary>
    private nint _cursorShapeManager;

    /// <summary>Bound <c>xdg_activation_v1</c> proxy.</summary>
    private nint _activationManager;

    /// <summary>Indicates whether globals have been disposed.</summary>
    private bool _disposed;

    /// <summary>
    ///     Performs an initial registry roundtrip and binds required and optional Wayland globals.
    /// </summary>
    /// <param name="connection">Active display connection.</param>
    /// <param name="tables">Protocol interface table.</param>
    /// <exception cref="InvalidOperationException">Thrown when required compositor globals (<c>wl_compositor</c>, <c>wl_shm</c>, <c>xdg_wm_base</c>) are absent.</exception>
    public WaylandGlobals(WaylandConnection connection, WaylandProtocolTables tables)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(tables);

        _tables = tables;
        _selfHandle = GCHandle.Alloc(this);
        try
        {
            Span<WaylandBindings.WlArgument> regArgs = stackalloc WaylandBindings.WlArgument[1];
            regArgs[0].O = 0;
            _registry = WaylandBindings.MarshalArgs(connection.Display, 1u, _tables.WlRegistry, 1u, 0u, regArgs);
            if (_registry == 0)
            {
                throw new InvalidOperationException("Failed to obtain wl_registry.");
            }

            _ = WaylandBindings.ProxyAddDispatcher(
                _registry,
                &RegistryDispatcher,
                null,
                (void*)GCHandle.ToIntPtr(_selfHandle));

            if (connection.Roundtrip() < 0)
            {
                throw new InvalidOperationException("Initial Wayland registry roundtrip failed.");
            }

            if (_compositor == 0 || _shm == 0 || _xdgWmBase == 0)
            {
                throw new InvalidOperationException("Wayland compositor is missing required wl_compositor, wl_shm, or xdg_wm_base globals.");
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Bound <c>wl_compositor</c> proxy.</summary>
    public nint Compositor => _compositor;

    /// <summary>Negotiated <c>wl_compositor</c> protocol version.</summary>
    public uint CompositorVersion { get; private set; }

    /// <summary>Bound <c>wl_shm</c> proxy.</summary>
    public nint Shm => _shm;

    /// <summary>Bound <c>wl_seat</c> proxy, or zero when no seat is advertised.</summary>
    public nint Seat => _seat;

    /// <summary>Negotiated <c>wl_seat</c> protocol version.</summary>
    public uint SeatVersion { get; private set; }

    /// <summary>Bound <c>wl_data_device_manager</c> proxy, or zero when unavailable.</summary>
    public nint DataDeviceManager => _dataDeviceManager;

    /// <summary>Negotiated <c>wl_data_device_manager</c> protocol version.</summary>
    public uint DataDeviceManagerVersion { get; private set; }

    /// <summary>Bound <c>xdg_wm_base</c> proxy.</summary>
    public nint XdgWmBase => _xdgWmBase;

    /// <summary>Negotiated <c>xdg_wm_base</c> protocol version.</summary>
    public uint XdgWmBaseVersion { get; private set; }

    /// <summary>Bound <c>zxdg_decoration_manager_v1</c> proxy, or zero when unavailable.</summary>
    public nint DecorationManager => _decorationManager;

    /// <summary>Bound <c>wp_fractional_scale_manager_v1</c> proxy, or zero when unavailable.</summary>
    public nint FractionalScaleManager => _fractionalScaleManager;

    /// <summary>Bound <c>wp_viewporter</c> proxy, or zero when unavailable.</summary>
    public nint Viewporter => _viewporter;

    /// <summary>Bound <c>wp_cursor_shape_manager_v1</c> proxy, or zero when unavailable.</summary>
    public nint CursorShapeManager => _cursorShapeManager;

    /// <summary>Bound <c>xdg_activation_v1</c> proxy, or zero when unavailable.</summary>
    public nint ActivationManager => _activationManager;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Utf8Marshaler.DestroyProxy(ref _activationManager, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _cursorShapeManager, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _viewporter, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _fractionalScaleManager, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _decorationManager, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _xdgWmBase, releaseOpcode: 0u, hasDestructor: true);
        Utf8Marshaler.DestroyProxy(ref _dataDeviceManager, releaseOpcode: 0u, hasDestructor: false);
        Utf8Marshaler.DestroyProxy(ref _seat, releaseOpcode: 3u, hasDestructor: SeatVersion >= 5u);
        Utf8Marshaler.DestroyProxy(ref _shm, releaseOpcode: 0u, hasDestructor: false);
        Utf8Marshaler.DestroyProxy(ref _compositor, releaseOpcode: 0u, hasDestructor: false);
        Utf8Marshaler.DestroyProxy(ref _registry, releaseOpcode: 0u, hasDestructor: false);

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Unmanaged Wayland callback invoked for <c>wl_registry.global</c> events.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Registry proxy pointer.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = global).</param>
    /// <param name="message">Protocol message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int RegistryDispatcher(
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
        if (!handle.IsAllocated || handle.Target is not WaylandGlobals self || self._disposed)
        {
            return 0;
        }

        self.BindIfRecognized(args[0].U, Marshal.PtrToStringUTF8((nint)args[1].S), args[2].U);
        return 0;
    }

    /// <summary>Binds a compositor global if it matches one of the interfaces used by DirectPixels.</summary>
    /// <param name="name">Registry numeric name.</param>
    /// <param name="ifaceName">Protocol interface name.</param>
    /// <param name="version">Maximum version offered by the compositor.</param>
    private void BindIfRecognized(uint name, string? ifaceName, uint version)
    {
        if (string.IsNullOrEmpty(ifaceName))
        {
            return;
        }

        switch (ifaceName)
        {
            case "wl_compositor" when _compositor == 0:
                CompositorVersion = Math.Min(version, 6u);
                _compositor = BindGlobal(name, ifaceName, _tables.WlCompositor, CompositorVersion);
                break;

            case "wl_shm" when _shm == 0:
                _shm = BindGlobal(name, ifaceName, _tables.WlShm, 1u);
                break;

            case "wl_seat" when _seat == 0:
                SeatVersion = Math.Min(version, 8u);
                _seat = BindGlobal(name, ifaceName, _tables.WlSeat, SeatVersion);
                break;

            case "wl_data_device_manager" when _dataDeviceManager == 0:
                DataDeviceManagerVersion = Math.Min(version, 3u);
                _dataDeviceManager = BindGlobal(name, ifaceName, _tables.WlDataDeviceManager, DataDeviceManagerVersion);
                break;

            case "xdg_wm_base" when _xdgWmBase == 0:
                XdgWmBaseVersion = Math.Min(version, 6u);
                _xdgWmBase = BindGlobal(name, ifaceName, _tables.XdgWmBase, XdgWmBaseVersion);
                break;

            case "zxdg_decoration_manager_v1" when _decorationManager == 0:
                _decorationManager = BindGlobal(name, ifaceName, _tables.ZxdgDecorationManagerV1, 1u);
                break;

            case "wp_fractional_scale_manager_v1" when _fractionalScaleManager == 0:
                _fractionalScaleManager = BindGlobal(name, ifaceName, _tables.WpFractionalScaleManagerV1, 1u);
                break;

            case "wp_viewporter" when _viewporter == 0:
                _viewporter = BindGlobal(name, ifaceName, _tables.WpViewporter, 1u);
                break;

            case "wp_cursor_shape_manager_v1" when _cursorShapeManager == 0:
                _cursorShapeManager = BindGlobal(name, ifaceName, _tables.WpCursorShapeManagerV1, 1u);
                break;

            case "xdg_activation_v1" when _activationManager == 0:
                _activationManager = BindGlobal(name, ifaceName, _tables.XdgActivationV1, 1u);
                break;
        }
    }

    /// <summary>Marshals <c>wl_registry.bind</c> for a specific interface and version.</summary>
    /// <param name="name">Registry numeric ID.</param>
    /// <param name="ifaceName">Interface name.</param>
    /// <param name="iface">Interface descriptor pointer.</param>
    /// <param name="version">Version to bind.</param>
    /// <returns>Bound proxy handle.</returns>
    private nint BindGlobal(uint name, string ifaceName, WaylandBindings.WlInterface* iface, uint version)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(ifaceName + "\0");
        fixed (byte* namePtr = utf8)
        {
            Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[4];
            args[0].U = name;
            args[1].S = namePtr;
            args[2].U = version;
            args[3].O = 0;
            return WaylandBindings.MarshalArgs(_registry, 0u, iface, version, 0u, args);
        }
    }
}
