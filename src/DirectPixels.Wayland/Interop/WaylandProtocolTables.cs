using System.Runtime.InteropServices;
using System.Text;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Pinned unmanaged <c>wl_interface</c> tables and wire constants for core Wayland and desktop extension protocols.
/// </summary>
internal sealed unsafe class WaylandProtocolTables
{
    /// <summary>Singleton holder allocating pinned protocol tables once per process.</summary>
    private static readonly Lazy<WaylandProtocolTables> LazyInstance = new(() => new WaylandProtocolTables());

    /// <summary>Shared initialized protocol table instance.</summary>
    public static WaylandProtocolTables Instance => LazyInstance.Value;

    /// <summary><c>WL_SHM_FORMAT_ARGB8888</c> pixel format constant.</summary>
    public const uint ShmFormatArgb8888 = 0u;

    /// <summary><c>WL_SHM_FORMAT_XRGB8888</c> opaque pixel format constant.</summary>
    public const uint ShmFormatXrgb8888 = 1u;

    /// <summary><c>WL_SEAT_CAPABILITY_POINTER</c> capability flag.</summary>
    public const uint SeatCapabilityPointer = 1u;

    /// <summary><c>WL_SEAT_CAPABILITY_KEYBOARD</c> capability flag.</summary>
    public const uint SeatCapabilityKeyboard = 2u;

    /// <summary>Linux <c>BTN_LEFT</c> evdev button code.</summary>
    public const uint BtnLeft = 0x110u;

    /// <summary>Linux <c>BTN_RIGHT</c> evdev button code.</summary>
    public const uint BtnRight = 0x111u;

    /// <summary>Linux <c>BTN_MIDDLE</c> evdev button code.</summary>
    public const uint BtnMiddle = 0x112u;

    /// <summary>Linux <c>BTN_SIDE</c> evdev button code.</summary>
    public const uint BtnSide = 0x113u;

    /// <summary>Linux <c>BTN_EXTRA</c> evdev button code.</summary>
    public const uint BtnExtra = 0x114u;

    /// <summary><c>WL_POINTER_BUTTON_STATE_PRESSED</c> constant.</summary>
    public const uint ButtonStatePressed = 1u;

    /// <summary><c>WL_KEYBOARD_KEY_STATE_PRESSED</c> constant.</summary>
    public const uint KeyStatePressed = 1u;

    /// <summary><c>WL_POINTER_AXIS_VERTICAL_SCROLL</c> constant.</summary>
    public const uint AxisVerticalScroll = 0u;

    /// <summary><c>WL_POINTER_AXIS_HORIZONTAL_SCROLL</c> constant.</summary>
    public const uint AxisHorizontalScroll = 1u;

    /// <summary><c>WL_KEYBOARD_KEYMAP_FORMAT_XKB_V1</c> constant.</summary>
    public const uint KeyboardKeymapFormatXkbV1 = 1u;

    /// <summary><c>XDG_TOPLEVEL_STATE_MAXIMIZED</c> constant.</summary>
    public const uint XdgToplevelStateMaximized = 1u;

    /// <summary><c>XDG_TOPLEVEL_STATE_FULLSCREEN</c> constant.</summary>
    public const uint XdgToplevelStateFullscreen = 2u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_NONE</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeNone = 0u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_TOP</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeTop = 1u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeBottom = 2u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_LEFT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeLeft = 4u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_TOP_LEFT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeTopLeft = 5u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM_LEFT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeBottomLeft = 6u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_RIGHT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeRight = 8u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_TOP_RIGHT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeTopRight = 9u;

    /// <summary><c>XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM_RIGHT</c> constant.</summary>
    public const uint XdgToplevelResizeEdgeBottomRight = 10u;

    /// <summary><c>ZXDG_TOPLEVEL_DECORATION_V1_MODE_CLIENT_SIDE</c> constant.</summary>
    public const uint ZxdgDecorationModeClientSide = 1u;

    /// <summary><c>ZXDG_TOPLEVEL_DECORATION_V1_MODE_SERVER_SIDE</c> constant.</summary>
    public const uint ZxdgDecorationModeServerSide = 2u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_DEFAULT</c> constant.</summary>
    public const uint CursorShapeDefault = 1u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_POINTER</c> constant.</summary>
    public const uint CursorShapePointer = 4u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_TEXT</c> constant.</summary>
    public const uint CursorShapeText = 9u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_EW_RESIZE</c> constant.</summary>
    public const uint CursorShapeEwResize = 26u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_NS_RESIZE</c> constant.</summary>
    public const uint CursorShapeNsResize = 27u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_NESW_RESIZE</c> constant.</summary>
    public const uint CursorShapeNeswResize = 28u;

    /// <summary><c>WP_CURSOR_SHAPE_DEVICE_V1_SHAPE_NWSE_RESIZE</c> constant.</summary>
    public const uint CursorShapeNwseResize = 29u;

    /// <summary><c>WL_DATA_DEVICE_MANAGER_DND_ACTION_COPY</c> drag-and-drop copy action flag.</summary>
    public const uint DndActionCopy = 1u;

    /// <summary>Core <c>wl_registry</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlRegistry { get; }

    /// <summary>Core <c>wl_compositor</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlCompositor { get; }

    /// <summary>Core <c>wl_shm</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlShm { get; }

    /// <summary>Core <c>wl_shm_pool</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlShmPool { get; }

    /// <summary>Core <c>wl_buffer</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlBuffer { get; }

    /// <summary>Core <c>wl_surface</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlSurface { get; }

    /// <summary>Core <c>wl_region</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlRegion { get; }

    /// <summary>Core <c>wl_seat</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlSeat { get; }

    /// <summary>Core <c>wl_pointer</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlPointer { get; }

    /// <summary>Core <c>wl_keyboard</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlKeyboard { get; }

    /// <summary>Core <c>wl_data_device_manager</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlDataDeviceManager { get; }

    /// <summary>Core <c>wl_data_device</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlDataDevice { get; }

    /// <summary>Core <c>wl_data_source</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlDataSource { get; }

    /// <summary>Core <c>wl_output</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlOutput { get; }

    /// <summary>Core <c>wl_callback</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WlCallback { get; }

    /// <summary>Extension <c>xdg_wm_base</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgWmBase { get; }

    /// <summary>Extension <c>xdg_positioner</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgPositioner { get; }

    /// <summary>Extension <c>xdg_surface</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgSurface { get; }

    /// <summary>Extension <c>xdg_toplevel</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgToplevel { get; }

    /// <summary>Extension <c>xdg_popup</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgPopup { get; }

    /// <summary>Extension <c>zxdg_decoration_manager_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* ZxdgDecorationManagerV1 { get; }

    /// <summary>Extension <c>zxdg_toplevel_decoration_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* ZxdgToplevelDecorationV1 { get; }

    /// <summary>Extension <c>wp_fractional_scale_manager_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpFractionalScaleManagerV1 { get; }

    /// <summary>Extension <c>wp_fractional_scale_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpFractionalScaleV1 { get; }

    /// <summary>Extension <c>wp_viewporter</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpViewporter { get; }

    /// <summary>Extension <c>wp_viewport</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpViewport { get; }

    /// <summary>Extension <c>wp_cursor_shape_manager_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpCursorShapeManagerV1 { get; }

    /// <summary>Extension <c>wp_cursor_shape_device_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* WpCursorShapeDeviceV1 { get; }

    /// <summary>Extension <c>xdg_activation_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgActivationV1 { get; }

    /// <summary>Extension <c>xdg_activation_token_v1</c> interface pointer.</summary>
    public WaylandBindings.WlInterface* XdgActivationTokenV1 { get; }

    /// <summary>
    ///     Resolves core <c>libwayland-client</c> interfaces and constructs pinned unmanaged extension protocol tables.
    /// </summary>
    private WaylandProtocolTables()
    {
        WlRegistry = WaylandBindings.GetCoreInterface("wl_registry_interface");
        WlCompositor = WaylandBindings.GetCoreInterface("wl_compositor_interface");
        WlShm = WaylandBindings.GetCoreInterface("wl_shm_interface");
        WlShmPool = WaylandBindings.GetCoreInterface("wl_shm_pool_interface");
        WlBuffer = WaylandBindings.GetCoreInterface("wl_buffer_interface");
        WlSurface = WaylandBindings.GetCoreInterface("wl_surface_interface");
        WlRegion = WaylandBindings.GetCoreInterface("wl_region_interface");
        WlSeat = WaylandBindings.GetCoreInterface("wl_seat_interface");
        WlPointer = WaylandBindings.GetCoreInterface("wl_pointer_interface");
        WlKeyboard = WaylandBindings.GetCoreInterface("wl_keyboard_interface");
        WlDataDeviceManager = WaylandBindings.GetCoreInterface("wl_data_device_manager_interface");
        WlDataDevice = WaylandBindings.GetCoreInterface("wl_data_device_interface");
        WlDataSource = WaylandBindings.GetCoreInterface("wl_data_source_interface");
        WlOutput = WaylandBindings.GetCoreInterface("wl_output_interface");
        WlCallback = WaylandBindings.GetCoreInterface("wl_callback_interface");

        XdgWmBase = AllocInterface();
        XdgPositioner = AllocInterface();
        XdgSurface = AllocInterface();
        XdgToplevel = AllocInterface();
        XdgPopup = AllocInterface();
        ZxdgDecorationManagerV1 = AllocInterface();
        ZxdgToplevelDecorationV1 = AllocInterface();
        WpFractionalScaleManagerV1 = AllocInterface();
        WpFractionalScaleV1 = AllocInterface();
        WpViewporter = AllocInterface();
        WpViewport = AllocInterface();
        WpCursorShapeManagerV1 = AllocInterface();
        WpCursorShapeDeviceV1 = AllocInterface();
        XdgActivationV1 = AllocInterface();
        XdgActivationTokenV1 = AllocInterface();

        WaylandBindings.WlInterface** nullTypes = (WaylandBindings.WlInterface**)NativeMemory.AllocZeroed((nuint)(8 * sizeof(WaylandBindings.WlInterface*)));

        InitializeXdgShell(nullTypes);
        InitializeDecorationAndScale(nullTypes);
        InitializeCursorAndActivation(nullTypes);
    }

    /// <summary>Populates <c>xdg-shell</c> interface tables.</summary>
    /// <param name="nullTypes">Shared zeroed type array for primitive-only messages.</param>
    private void InitializeXdgShell(WaylandBindings.WlInterface** nullTypes)
    {
        var wmBaseMethods = AllocMessages(4);
        InitMessage(wmBaseMethods, 0, "destroy", "", nullTypes);
        InitMessage(wmBaseMethods, 1, "create_positioner", "n", AllocTypes(XdgPositioner));
        InitMessage(wmBaseMethods, 2, "get_xdg_surface", "no", AllocTypes(XdgSurface, WlSurface));
        InitMessage(wmBaseMethods, 3, "pong", "u", nullTypes);
        var wmBaseEvents = AllocMessages(1);
        InitMessage(wmBaseEvents, 0, "ping", "u", nullTypes);
        InitInterface(XdgWmBase, "xdg_wm_base", 6, wmBaseMethods, 4, wmBaseEvents, 1);

        var positionerMethods = AllocMessages(10);
        InitMessage(positionerMethods, 0, "destroy", "", nullTypes);
        InitMessage(positionerMethods, 1, "set_size", "ii", nullTypes);
        InitMessage(positionerMethods, 2, "set_anchor_rect", "iiii", nullTypes);
        InitMessage(positionerMethods, 3, "set_anchor", "u", nullTypes);
        InitMessage(positionerMethods, 4, "set_gravity", "u", nullTypes);
        InitMessage(positionerMethods, 5, "set_constraint_adjustment", "u", nullTypes);
        InitMessage(positionerMethods, 6, "set_offset", "ii", nullTypes);
        InitMessage(positionerMethods, 7, "set_reactive", "3", nullTypes);
        InitMessage(positionerMethods, 8, "set_parent_size", "3ii", nullTypes);
        InitMessage(positionerMethods, 9, "set_parent_configure", "3u", nullTypes);
        InitInterface(XdgPositioner, "xdg_positioner", 6, positionerMethods, 10, null, 0);

        var xdgSurfaceMethods = AllocMessages(5);
        InitMessage(xdgSurfaceMethods, 0, "destroy", "", nullTypes);
        InitMessage(xdgSurfaceMethods, 1, "get_toplevel", "n", AllocTypes(XdgToplevel));
        InitMessage(xdgSurfaceMethods, 2, "get_popup", "n?oo", AllocTypes(XdgPopup, XdgSurface, XdgPositioner));
        InitMessage(xdgSurfaceMethods, 3, "set_window_geometry", "iiii", nullTypes);
        InitMessage(xdgSurfaceMethods, 4, "ack_configure", "u", nullTypes);
        var xdgSurfaceEvents = AllocMessages(1);
        InitMessage(xdgSurfaceEvents, 0, "configure", "u", nullTypes);
        InitInterface(XdgSurface, "xdg_surface", 6, xdgSurfaceMethods, 5, xdgSurfaceEvents, 1);

        var toplevelMethods = AllocMessages(14);
        InitMessage(toplevelMethods, 0, "destroy", "", nullTypes);
        InitMessage(toplevelMethods, 1, "set_parent", "?o", AllocTypes(XdgToplevel));
        InitMessage(toplevelMethods, 2, "set_title", "s", nullTypes);
        InitMessage(toplevelMethods, 3, "set_app_id", "s", nullTypes);
        InitMessage(toplevelMethods, 4, "show_window_menu", "ouii", AllocTypes(WlSeat, null, null, null));
        InitMessage(toplevelMethods, 5, "move", "ou", AllocTypes(WlSeat, null));
        InitMessage(toplevelMethods, 6, "resize", "ouu", AllocTypes(WlSeat, null, null));
        InitMessage(toplevelMethods, 7, "set_max_size", "ii", nullTypes);
        InitMessage(toplevelMethods, 8, "set_min_size", "ii", nullTypes);
        InitMessage(toplevelMethods, 9, "set_maximized", "", nullTypes);
        InitMessage(toplevelMethods, 10, "unset_maximized", "", nullTypes);
        InitMessage(toplevelMethods, 11, "set_fullscreen", "?o", AllocTypes(WlOutput));
        InitMessage(toplevelMethods, 12, "unset_fullscreen", "", nullTypes);
        InitMessage(toplevelMethods, 13, "set_minimized", "", nullTypes);
        var toplevelEvents = AllocMessages(4);
        InitMessage(toplevelEvents, 0, "configure", "iia", nullTypes);
        InitMessage(toplevelEvents, 1, "close", "", nullTypes);
        InitMessage(toplevelEvents, 2, "configure_bounds", "4ii", nullTypes);
        InitMessage(toplevelEvents, 3, "wm_capabilities", "5a", nullTypes);
        InitInterface(XdgToplevel, "xdg_toplevel", 6, toplevelMethods, 14, toplevelEvents, 4);

        var popupMethods = AllocMessages(3);
        InitMessage(popupMethods, 0, "destroy", "", nullTypes);
        InitMessage(popupMethods, 1, "grab", "ou", AllocTypes(WlSeat, null));
        InitMessage(popupMethods, 2, "reposition", "3ou", AllocTypes(XdgPositioner, null));
        var popupEvents = AllocMessages(3);
        InitMessage(popupEvents, 0, "configure", "iiii", nullTypes);
        InitMessage(popupEvents, 1, "popup_done", "", nullTypes);
        InitMessage(popupEvents, 2, "repositioned", "3u", nullTypes);
        InitInterface(XdgPopup, "xdg_popup", 6, popupMethods, 3, popupEvents, 3);
    }

    /// <summary>Populates decoration, fractional-scale, and viewporter extension tables.</summary>
    /// <param name="nullTypes">Shared zeroed type array for primitive-only messages.</param>
    private void InitializeDecorationAndScale(WaylandBindings.WlInterface** nullTypes)
    {
        var decMgrMethods = AllocMessages(2);
        InitMessage(decMgrMethods, 0, "destroy", "", nullTypes);
        InitMessage(decMgrMethods, 1, "get_toplevel_decoration", "no", AllocTypes(ZxdgToplevelDecorationV1, XdgToplevel));
        InitInterface(ZxdgDecorationManagerV1, "zxdg_decoration_manager_v1", 1, decMgrMethods, 2, null, 0);

        var decMethods = AllocMessages(3);
        InitMessage(decMethods, 0, "destroy", "", nullTypes);
        InitMessage(decMethods, 1, "set_mode", "u", nullTypes);
        InitMessage(decMethods, 2, "unset_mode", "", nullTypes);
        var decEvents = AllocMessages(1);
        InitMessage(decEvents, 0, "configure", "u", nullTypes);
        InitInterface(ZxdgToplevelDecorationV1, "zxdg_toplevel_decoration_v1", 1, decMethods, 3, decEvents, 1);

        var fracMgrMethods = AllocMessages(2);
        InitMessage(fracMgrMethods, 0, "destroy", "", nullTypes);
        InitMessage(fracMgrMethods, 1, "get_fractional_scale", "no", AllocTypes(WpFractionalScaleV1, WlSurface));
        InitInterface(WpFractionalScaleManagerV1, "wp_fractional_scale_manager_v1", 1, fracMgrMethods, 2, null, 0);

        var fracMethods = AllocMessages(1);
        InitMessage(fracMethods, 0, "destroy", "", nullTypes);
        var fracEvents = AllocMessages(1);
        InitMessage(fracEvents, 0, "preferred_scale", "u", nullTypes);
        InitInterface(WpFractionalScaleV1, "wp_fractional_scale_v1", 1, fracMethods, 1, fracEvents, 1);

        var vpMgrMethods = AllocMessages(2);
        InitMessage(vpMgrMethods, 0, "destroy", "", nullTypes);
        InitMessage(vpMgrMethods, 1, "get_viewport", "no", AllocTypes(WpViewport, WlSurface));
        InitInterface(WpViewporter, "wp_viewporter", 1, vpMgrMethods, 2, null, 0);

        var vpMethods = AllocMessages(3);
        InitMessage(vpMethods, 0, "destroy", "", nullTypes);
        InitMessage(vpMethods, 1, "set_source", "ffff", nullTypes);
        InitMessage(vpMethods, 2, "set_destination", "ii", nullTypes);
        InitInterface(WpViewport, "wp_viewport", 1, vpMethods, 3, null, 0);
    }

    /// <summary>Populates cursor-shape and <c>xdg_activation_v1</c> extension tables.</summary>
    /// <param name="nullTypes">Shared zeroed type array for primitive-only messages.</param>
    private void InitializeCursorAndActivation(WaylandBindings.WlInterface** nullTypes)
    {
        var cursorMgrMethods = AllocMessages(3);
        InitMessage(cursorMgrMethods, 0, "destroy", "", nullTypes);
        InitMessage(cursorMgrMethods, 1, "get_pointer", "no", AllocTypes(WpCursorShapeDeviceV1, WlPointer));
        InitMessage(cursorMgrMethods, 2, "get_tablet_tool_v2", "no", AllocTypes(WpCursorShapeDeviceV1, null));
        InitInterface(WpCursorShapeManagerV1, "wp_cursor_shape_manager_v1", 1, cursorMgrMethods, 3, null, 0);

        var cursorDevMethods = AllocMessages(2);
        InitMessage(cursorDevMethods, 0, "destroy", "", nullTypes);
        InitMessage(cursorDevMethods, 1, "set_shape", "uu", nullTypes);
        InitInterface(WpCursorShapeDeviceV1, "wp_cursor_shape_device_v1", 1, cursorDevMethods, 2, null, 0);

        var activationMethods = AllocMessages(3);
        InitMessage(activationMethods, 0, "destroy", "", nullTypes);
        InitMessage(activationMethods, 1, "get_activation_token", "n", AllocTypes(XdgActivationTokenV1));
        InitMessage(activationMethods, 2, "activate", "so", AllocTypes(null, WlSurface));
        InitInterface(XdgActivationV1, "xdg_activation_v1", 1, activationMethods, 3, null, 0);

        var tokenMethods = AllocMessages(5);
        InitMessage(tokenMethods, 0, "set_serial", "uo", AllocTypes(null, WlSeat));
        InitMessage(tokenMethods, 1, "set_app_id", "s", nullTypes);
        InitMessage(tokenMethods, 2, "set_surface", "o", AllocTypes(WlSurface));
        InitMessage(tokenMethods, 3, "commit", "", nullTypes);
        InitMessage(tokenMethods, 4, "destroy", "", nullTypes);
        var tokenEvents = AllocMessages(1);
        InitMessage(tokenEvents, 0, "done", "s", nullTypes);
        InitInterface(XdgActivationTokenV1, "xdg_activation_token_v1", 1, tokenMethods, 5, tokenEvents, 1);
    }

    /// <summary>Allocates a zeroed unmanaged <see cref="WaylandBindings.WlInterface"/> structure.</summary>
    /// <returns>Pointer to the allocated descriptor.</returns>
    private static WaylandBindings.WlInterface* AllocInterface()
        => (WaylandBindings.WlInterface*)NativeMemory.AllocZeroed((nuint)sizeof(WaylandBindings.WlInterface));

    /// <summary>Allocates a zeroed unmanaged array of <see cref="WaylandBindings.WlMessage"/> entries.</summary>
    /// <param name="count">Number of messages to allocate.</param>
    /// <returns>Pointer to the allocated message array.</returns>
    private static WaylandBindings.WlMessage* AllocMessages(int count)
        => (WaylandBindings.WlMessage*)NativeMemory.AllocZeroed((nuint)(count * sizeof(WaylandBindings.WlMessage)));

    /// <summary>Allocates a null-terminated UTF-8 string in unmanaged memory.</summary>
    /// <param name="value">String value.</param>
    /// <returns>Unmanaged UTF-8 pointer.</returns>
    private static byte* AllocUtf8String(string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        byte* ptr = (byte*)NativeMemory.AllocZeroed((nuint)(bytes.Length + 1));
        bytes.AsSpan().CopyTo(new Span<byte>(ptr, bytes.Length));
        return ptr;
    }

    /// <summary>Allocates an unmanaged array of interface pointers for a protocol message signature.</summary>
    /// <param name="t0">First argument interface.</param>
    /// <returns>Unmanaged interface pointer array.</returns>
    private static WaylandBindings.WlInterface** AllocTypes(WaylandBindings.WlInterface* t0)
    {
        WaylandBindings.WlInterface** ptr = (WaylandBindings.WlInterface**)NativeMemory.AllocZeroed((nuint)sizeof(WaylandBindings.WlInterface*));
        ptr[0] = t0;
        return ptr;
    }

    /// <summary>Allocates a two-element unmanaged array of interface pointers.</summary>
    /// <param name="t0">First argument interface.</param>
    /// <param name="t1">Second argument interface.</param>
    /// <returns>Unmanaged interface pointer array.</returns>
    private static WaylandBindings.WlInterface** AllocTypes(WaylandBindings.WlInterface* t0, WaylandBindings.WlInterface* t1)
    {
        WaylandBindings.WlInterface** ptr = (WaylandBindings.WlInterface**)NativeMemory.AllocZeroed((nuint)(2 * sizeof(WaylandBindings.WlInterface*)));
        ptr[0] = t0;
        ptr[1] = t1;
        return ptr;
    }

    /// <summary>Allocates a three-element unmanaged array of interface pointers.</summary>
    /// <param name="t0">First argument interface.</param>
    /// <param name="t1">Second argument interface.</param>
    /// <param name="t2">Third argument interface.</param>
    /// <returns>Unmanaged interface pointer array.</returns>
    private static WaylandBindings.WlInterface** AllocTypes(WaylandBindings.WlInterface* t0, WaylandBindings.WlInterface* t1, WaylandBindings.WlInterface* t2)
    {
        WaylandBindings.WlInterface** ptr = (WaylandBindings.WlInterface**)NativeMemory.AllocZeroed((nuint)(3 * sizeof(WaylandBindings.WlInterface*)));
        ptr[0] = t0;
        ptr[1] = t1;
        ptr[2] = t2;
        return ptr;
    }

    /// <summary>Allocates a four-element unmanaged array of interface pointers.</summary>
    /// <param name="t0">First argument interface.</param>
    /// <param name="t1">Second argument interface.</param>
    /// <param name="t2">Third argument interface.</param>
    /// <param name="t3">Fourth argument interface.</param>
    /// <returns>Unmanaged interface pointer array.</returns>
    private static WaylandBindings.WlInterface** AllocTypes(WaylandBindings.WlInterface* t0, WaylandBindings.WlInterface* t1, WaylandBindings.WlInterface* t2, WaylandBindings.WlInterface* t3)
    {
        WaylandBindings.WlInterface** ptr = (WaylandBindings.WlInterface**)NativeMemory.AllocZeroed((nuint)(4 * sizeof(WaylandBindings.WlInterface*)));
        ptr[0] = t0;
        ptr[1] = t1;
        ptr[2] = t2;
        ptr[3] = t3;
        return ptr;
    }

    /// <summary>Populates a message entry inside a protocol table.</summary>
    /// <param name="messages">Target message array.</param>
    /// <param name="index">Opcode index.</param>
    /// <param name="name">Wire message name.</param>
    /// <param name="signature">Wire signature string.</param>
    /// <param name="types">Argument interface descriptor array.</param>
    private static void InitMessage(WaylandBindings.WlMessage* messages, int index, string name, string signature, WaylandBindings.WlInterface** types)
    {
        messages[index].Name = AllocUtf8String(name);
        messages[index].Signature = AllocUtf8String(signature);
        messages[index].Types = types;
    }

    /// <summary>Populates an interface descriptor with its requests and events.</summary>
    /// <param name="iface">Target interface descriptor.</param>
    /// <param name="name">Protocol interface name.</param>
    /// <param name="version">Maximum supported version.</param>
    /// <param name="methods">Request message table.</param>
    /// <param name="methodCount">Number of requests.</param>
    /// <param name="events">Event message table.</param>
    /// <param name="eventCount">Number of events.</param>
    private static void InitInterface(WaylandBindings.WlInterface* iface, string name, int version, WaylandBindings.WlMessage* methods, int methodCount, WaylandBindings.WlMessage* events, int eventCount)
    {
        iface->Name = AllocUtf8String(name);
        iface->Version = version;
        iface->MethodCount = methodCount;
        iface->Methods = methods;
        iface->EventCount = eventCount;
        iface->Events = events;
    }
}
