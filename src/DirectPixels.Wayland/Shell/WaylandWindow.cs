using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using DirectPixels.Raster.Abstractions;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.DataTransfer;
using DirectPixels.Wayland.Input;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Thin <see cref="IWindow"/> facade composing the Wayland connection, globals, <c>xdg-shell</c> window, scale controller, frame pacer, seat input, data device, and SIMD raster canvas.
/// </summary>
internal sealed class WaylandWindow : IWindow, IPointerWindowHost
{
    /// <summary>Shared FIFO queue for Wayland events.</summary>
    private readonly WaylandEventQueue _events = new();

    /// <summary>SIMD raster canvas bound to active SHM backbuffers.</summary>
    private readonly IRasterCanvas _canvas = RasterCanvasFactory.Create();

    /// <summary>Wayland display socket connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Bound Wayland compositor globals.</summary>
    private readonly WaylandGlobals _globals;

    /// <summary>Shell surface and toplevel controller.</summary>
    private readonly XdgShellWindow _shellWindow;

    /// <summary>Fractional/integer DPI scale and viewport controller.</summary>
    private readonly SurfaceScaleController _scaleController;

    /// <summary>SHM backbuffer pool and VSync frame pacer.</summary>
    private readonly FramePacer _framePacer;

    /// <summary>Seat managing pointer and keyboard input.</summary>
    private readonly WaylandSeat _seat;

    /// <summary>Optional Wayland data device handling clipboard and drag-and-drop.</summary>
    private readonly WaylandDataDevice? _dataDevice;

    /// <summary>Window activation client for <c>xdg_activation_v1</c>.</summary>
    private readonly XdgActivationClient _activation;

    /// <summary>Segregated <see cref="IWindowEventSource"/> facade.</summary>
    private readonly WaylandEventSource _eventSource;

    /// <summary>Segregated <see cref="IWindowChrome"/> facade.</summary>
    private readonly WaylandWindowChrome _chrome;

    /// <summary>Segregated <see cref="IClipboard"/> facade.</summary>
    private readonly WaylandClipboard _clipboard;

    /// <summary>Indicates whether the window has been disposed.</summary>
    private bool _disposed;

    /// <summary>Connects to Wayland, configures an <c>xdg_toplevel</c> window, and prepares initial SHM backbuffers.</summary>
    /// <param name="options">Initial window options.</param>
    public WaylandWindow(WindowOptions options)
    {
        WaylandProtocolTables tables = WaylandProtocolTables.Instance;
        _connection = new WaylandConnection();
        try
        {
            _globals = new WaylandGlobals(_connection, tables);
            _shellWindow = new XdgShellWindow(_connection, _globals, tables, _events, options, OnShellConfigured);
            _scaleController = new SurfaceScaleController(_globals, tables, _shellWindow.Surface, options.InitialDpiScale, OnDpiScaleChanged);
            _framePacer = new FramePacer(_connection, _globals, tables, _events, _canvas, _shellWindow.Surface);
            _seat = new WaylandSeat(_globals, _events, this);
            if (_globals.Seat != 0 && _globals.DataDeviceManager != 0)
            {
                _dataDevice = new WaylandDataDevice(
                    _connection.Display,
                    _globals.DataDeviceManager,
                    _globals.DataDeviceManagerVersion,
                    _globals.Seat,
                    _events,
                    () => _scaleController.DpiScale);
            }

            _activation = new XdgActivationClient(_connection, _globals, tables, _shellWindow.Surface, options.AppId);
            _eventSource = new WaylandEventSource(_connection, _events, _seat, () => _disposed);
            _chrome = new WaylandWindowChrome(_connection, _shellWindow, _seat, _activation);
            _clipboard = new WaylandClipboard(_dataDevice, () => _seat.LastInputSerial);

            _shellWindow.CommitInitialEmptySurface();
            ReallocateBackbuffer();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public string BackendName => "Linux (Wayland SHM)";

    /// <inheritdoc />
    public WindowMetrics Metrics => new(
        _shellWindow.LogicalSize,
        _framePacer.PhysicalSize,
        _scaleController.DpiScale,
        _shellWindow.State);

    /// <inheritdoc />
    public IPixelCanvas Canvas => _canvas;

    /// <inheritdoc />
    public IWindowEventSource Events => _eventSource;

    /// <inheritdoc />
    public IWindowChrome Chrome => _chrome;

    /// <inheritdoc />
    public IClipboard Clipboard => _clipboard;

    /// <inheritdoc />
    public bool IsFramePending => _framePacer.IsFramePending;

    /// <inheritdoc />
    PixelSize IPointerWindowHost.LogicalSize => _shellWindow.LogicalSize;

    /// <inheritdoc />
    float IPointerWindowHost.DpiScale => _scaleController.DpiScale;

    /// <inheritdoc />
    bool IPointerWindowHost.UseNativeFrame => _shellWindow.UseNativeFrame;

    /// <inheritdoc />
    public void PrepareFrame()
    {
        if (!_disposed)
        {
            _framePacer.PrepareFrame();
        }
    }

    /// <inheritdoc />
    public void Present()
    {
        if (!_disposed)
        {
            _framePacer.CommitFrame(_shellWindow.LogicalSize, () => _scaleController.ApplyViewportOrScale(_shellWindow.LogicalSize));
        }
    }

    /// <inheritdoc />
    void IPointerWindowHost.StartInteractiveMove(uint serial)
        => _shellWindow.StartInteractiveMove(serial);

    /// <inheritdoc />
    void IPointerWindowHost.StartInteractiveResize(uint serial, WindowHitRegion region)
        => _shellWindow.StartInteractiveResize(serial, region);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _activation?.Dispose();
        _dataDevice?.Dispose();
        _seat?.Dispose();
        _framePacer?.Dispose();
        _scaleController?.Dispose();
        _shellWindow?.Dispose();
        _globals?.Dispose();
        _canvas.Dispose();
        _connection.Dispose();
    }

    /// <summary>Handles post-initial <c>xdg_surface.configure</c> updates by resizing SHM buffers and enqueuing resize/expose events.</summary>
    /// <param name="sizeChanged">Whether the logical dimensions changed.</param>
    private void OnShellConfigured(bool sizeChanged)
    {
        PixelSize expectedPhysical = _scaleController.ComputePhysicalSize(_shellWindow.LogicalSize);
        if (sizeChanged || expectedPhysical != _framePacer.PhysicalSize)
        {
            ReallocateBackbuffer();
            EnqueueResizeEvent();
            return;
        }

        _events.Enqueue(new WindowEvent.Exposed());
    }

    /// <summary>Handles compositor DPI scale changes by reallocating SHM buffers and notifying callers.</summary>
    /// <param name="nextScale">Updated scale factor.</param>
    private void OnDpiScaleChanged(float nextScale)
    {
        ReallocateBackbuffer();
        EnqueueResizeEvent();
    }

    /// <summary>Updates the opaque region hint and reallocates SHM backbuffers for the active physical size.</summary>
    private void ReallocateBackbuffer()
    {
        PixelSize logical = _shellWindow.LogicalSize;
        PixelSize physical = _scaleController.ComputePhysicalSize(logical);
        _scaleController.UpdateOpaqueRegion(logical);
        _framePacer.Reallocate(physical);
    }

    /// <summary>Enqueues a <see cref="WindowEvent.Resized"/> reflecting current window metrics.</summary>
    private void EnqueueResizeEvent()
    {
        _events.Enqueue(new WindowEvent.Resized
        {
            LogicalSize = _shellWindow.LogicalSize,
            PhysicalSize = _framePacer.PhysicalSize,
            DpiScale = _scaleController.DpiScale,
        });
    }
}
