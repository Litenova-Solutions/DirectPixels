using System.Runtime.InteropServices;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Source-generated P/Invoke bindings to <c>libwayland-client.so.0</c> with safe lazy library probing.
/// </summary>
internal static unsafe partial class WaylandBindings
{
    /// <summary>Shared library soname for the Wayland client library.</summary>
    private const string LibName = "libwayland-client.so.0";

    /// <summary>Synchronization lock guarding one-time native library probing.</summary>
    private static readonly Lock LoadLock = new();

    /// <summary>Loaded handle for <c>libwayland-client.so.0</c>, or zero when unavailable.</summary>
    private static nint libraryHandle;

    /// <summary>Indicates whether loading has already been attempted.</summary>
    private static bool loadAttempted;

    /// <summary>Indicates whether <c>libwayland-client.so.0</c> loaded successfully.</summary>
    private static bool isLoaded;

    /// <summary>Wayland marshal flag destroying the client proxy upon sending a destructor request.</summary>
    public const uint MarshalFlagDestroy = 1u;

    /// <summary>
    ///     Probes and loads <c>libwayland-client.so.0</c> once without throwing when absent.
    /// </summary>
    /// <returns><see langword="true"/> when the Wayland client library is available; otherwise <see langword="false"/>.</returns>
    public static bool TryEnsureLoaded()
    {
        lock (LoadLock)
        {
            if (loadAttempted)
            {
                return isLoaded;
            }

            loadAttempted = true;
            isLoaded = NativeLibrary.TryLoad(LibName, out libraryHandle);
            return isLoaded;
        }
    }

    /// <summary>
    ///     Resolves an exported core <c>wl_interface</c> symbol from <c>libwayland-client.so.0</c>.
    /// </summary>
    /// <param name="symbolName">Exported C symbol name such as <c>wl_surface_interface</c>.</param>
    /// <returns>Pointer to the native interface descriptor, or <see langword="null"/> when not found.</returns>
    public static WlInterface* GetCoreInterface(string symbolName)
    {
        if (!TryEnsureLoaded())
        {
            return null;
        }

        return NativeLibrary.TryGetExport(libraryHandle, symbolName, out nint address)
            ? (WlInterface*)address
            : null;
    }

    /// <summary>
    ///     Marshals a zero-argument Wayland protocol request on <paramref name="proxy"/>.
    /// </summary>
    /// <param name="proxy">Target Wayland object proxy.</param>
    /// <param name="opcode">Protocol request opcode.</param>
    /// <param name="flags">Optional marshal flags such as <see cref="MarshalFlagDestroy"/>.</param>
    /// <returns>Newly created proxy handle when applicable, or zero.</returns>
    public static nint MarshalVoid(nint proxy, uint opcode, uint flags = 0u)
        => ProxyMarshalArrayFlags(proxy, opcode, null, ProxyGetVersion(proxy), flags, null);

    /// <summary>
    ///     Marshals a parameterized Wayland protocol request on <paramref name="proxy"/>.
    /// </summary>
    /// <param name="proxy">Target Wayland object proxy.</param>
    /// <param name="opcode">Protocol request opcode.</param>
    /// <param name="iface">Interface descriptor for a newly constructed object, or <see langword="null"/>.</param>
    /// <param name="version">Protocol version for the constructed object.</param>
    /// <param name="flags">Optional marshal flags.</param>
    /// <param name="args">Span of wire arguments matching the request signature.</param>
    /// <returns>Newly created proxy handle when <paramref name="iface"/> is non-null, or zero.</returns>
    public static nint MarshalArgs(nint proxy, uint opcode, WlInterface* iface, uint version, uint flags, Span<WlArgument> args)
    {
        if (args.Length == 0)
        {
            return ProxyMarshalArrayFlags(proxy, opcode, iface, version, flags, null);
        }

        fixed (WlArgument* argsPtr = args)
        {
            return ProxyMarshalArrayFlags(proxy, opcode, iface, version, flags, argsPtr);
        }
    }

    /// <summary>Converts a 24.8 signed Wayland fixed-point coordinate to a double.</summary>
    /// <param name="wlFixed">Raw 24.8 fixed-point integer.</param>
    /// <returns>Floating-point value.</returns>
    public static double FixedToDouble(int wlFixed)
        => wlFixed / 256.0;

    /// <summary>Connects to the named or default Wayland display socket.</summary>
    /// <param name="name">Optional display name, or <see langword="null"/> to read <c>WAYLAND_DISPLAY</c>.</param>
    /// <returns>Native <c>wl_display</c> handle, or zero on failure.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_connect", StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint DisplayConnect(string? name);

    /// <summary>Disconnects and frees a <c>wl_display</c> connection.</summary>
    /// <param name="display">Connected display handle.</param>
    [LibraryImport(LibName, EntryPoint = "wl_display_disconnect")]
    public static partial void DisplayDisconnect(nint display);

    /// <summary>Returns the underlying Unix socket file descriptor for <paramref name="display"/>.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns>Socket file descriptor.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_get_fd")]
    public static partial int DisplayGetFd(nint display);

    /// <summary>Flushes buffered outgoing Wayland requests to the compositor socket.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns>Number of bytes written, or <c>-1</c> on error.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_flush")]
    public static partial int DisplayFlush(nint display);

    /// <summary>Blocks until the compositor processes all previously sent requests.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns>Number of dispatched events, or <c>-1</c> on error.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_roundtrip")]
    public static partial int DisplayRoundtrip(nint display);

    /// <summary>Reads and dispatches events from the compositor, blocking if none are queued.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns>Number of dispatched events, or <c>-1</c> on error.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_dispatch")]
    public static partial int DisplayDispatch(nint display);

    /// <summary>Dispatches already-queued events without reading from the socket.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns>Number of dispatched events, or <c>-1</c> on error.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_dispatch_pending")]
    public static partial int DisplayDispatchPending(nint display);

    /// <summary>Prepares the display queue for an external <c>poll</c> wait.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns><c>0</c> if ready to poll, or <c>-1</c> if pending events must be dispatched first.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_prepare_read")]
    public static partial int DisplayPrepareRead(nint display);

    /// <summary>Reads incoming events from the socket after a successful <see cref="DisplayPrepareRead"/> and <c>poll</c>.</summary>
    /// <param name="display">Connected display handle.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> on error.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_display_read_events")]
    public static partial int DisplayReadEvents(nint display);

    /// <summary>Cancels a pending read prepared by <see cref="DisplayPrepareRead"/>.</summary>
    /// <param name="display">Connected display handle.</param>
    [LibraryImport(LibName, EntryPoint = "wl_display_cancel_read")]
    public static partial void DisplayCancelRead(nint display);

    /// <summary>Marshals a protocol request with an explicit argument array and flags.</summary>
    /// <param name="proxy">Target proxy.</param>
    /// <param name="opcode">Request opcode.</param>
    /// <param name="iface">Interface of any newly allocated return proxy.</param>
    /// <param name="version">Version of any newly allocated return proxy.</param>
    /// <param name="flags">Marshal flags.</param>
    /// <param name="args">Pointer to the argument array.</param>
    /// <returns>Newly created proxy handle, or zero.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_proxy_marshal_array_flags")]
    public static partial nint ProxyMarshalArrayFlags(nint proxy, uint opcode, WlInterface* iface, uint version, uint flags, WlArgument* args);

    /// <summary>Attaches a low-level unmanaged event dispatcher callback to a Wayland proxy.</summary>
    /// <param name="proxy">Target proxy.</param>
    /// <param name="dispatcher">Unmanaged Cdecl dispatcher callback.</param>
    /// <param name="implementation">Opaque implementation pointer forwarded to the callback.</param>
    /// <param name="data">Opaque user data pointer stored on the proxy.</param>
    /// <returns><c>0</c> on success, or <c>-1</c> if a listener is already attached.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_proxy_add_dispatcher")]
    public static partial int ProxyAddDispatcher(nint proxy, delegate* unmanaged[Cdecl]<void*, void*, uint, WlMessage*, WlArgument*, int> dispatcher, void* implementation, void* data);

    /// <summary>Destroys a client-side Wayland proxy without sending a protocol request.</summary>
    /// <param name="proxy">Proxy to destroy.</param>
    [LibraryImport(LibName, EntryPoint = "wl_proxy_destroy")]
    public static partial void ProxyDestroy(nint proxy);

    /// <summary>Returns the negotiated protocol version of <paramref name="proxy"/>.</summary>
    /// <param name="proxy">Target proxy.</param>
    /// <returns>Negotiated version number.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_proxy_get_version")]
    public static partial uint ProxyGetVersion(nint proxy);

    /// <summary>Returns the opaque user data pointer previously associated with <paramref name="proxy"/>.</summary>
    /// <param name="proxy">Target proxy.</param>
    /// <returns>Stored user data pointer.</returns>
    [LibraryImport(LibName, EntryPoint = "wl_proxy_get_user_data")]
    public static partial nint ProxyGetUserData(nint proxy);

    /// <summary>Native <c>struct wl_message</c> signature descriptor.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WlMessage
    {
        /// <summary>Null-terminated UTF-8 message name.</summary>
        public byte* Name;

        /// <summary>Null-terminated UTF-8 Wayland argument signature.</summary>
        public byte* Signature;

        /// <summary>Array of argument interface descriptors.</summary>
        public WlInterface** Types;
    }

    /// <summary>Native <c>struct wl_interface</c> protocol interface descriptor.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WlInterface
    {
        /// <summary>Null-terminated UTF-8 interface name.</summary>
        public byte* Name;

        /// <summary>Maximum supported interface version.</summary>
        public int Version;

        /// <summary>Number of requests in <see cref="Methods"/>.</summary>
        public int MethodCount;

        /// <summary>Pointer to request message descriptors.</summary>
        public WlMessage* Methods;

        /// <summary>Number of events in <see cref="Events"/>.</summary>
        public int EventCount;

        /// <summary>Pointer to event message descriptors.</summary>
        public WlMessage* Events;
    }

    /// <summary>Native <c>struct wl_array</c> dynamic byte buffer passed in protocol events.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WlArray
    {
        /// <summary>Occupied byte length.</summary>
        public nuint Size;

        /// <summary>Allocated capacity in bytes.</summary>
        public nuint Alloc;

        /// <summary>Pointer to array data.</summary>
        public void* Data;
    }

    /// <summary>Native <c>union wl_argument</c> wire value passed to and from Wayland dispatchers.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public struct WlArgument
    {
        /// <summary>Signed 32-bit integer argument (<c>i</c>).</summary>
        [FieldOffset(0)]
        public int I;

        /// <summary>Unsigned 32-bit integer argument (<c>u</c>).</summary>
        [FieldOffset(0)]
        public uint U;

        /// <summary>24.8 signed fixed-point argument (<c>f</c>).</summary>
        [FieldOffset(0)]
        public int F;

        /// <summary>Null-terminated UTF-8 string pointer (<c>s</c>).</summary>
        [FieldOffset(0)]
        public byte* S;

        /// <summary>Wayland object proxy pointer (<c>o</c>).</summary>
        [FieldOffset(0)]
        public nint O;

        /// <summary>Newly allocated object ID (<c>n</c>).</summary>
        [FieldOffset(0)]
        public uint N;

        /// <summary>Pointer to a <see cref="WlArray"/> (<c>a</c>).</summary>
        [FieldOffset(0)]
        public WlArray* A;

        /// <summary>POSIX file descriptor (<c>h</c>).</summary>
        [FieldOffset(0)]
        public int H;
    }
}
