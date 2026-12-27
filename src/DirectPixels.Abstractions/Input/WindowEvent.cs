using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Abstractions.Input;

/// <summary>
///     Closed union of lifecycle, pointer, keyboard, drag-and-drop, and wakeup events delivered by an <see cref="IWindowEventSource"/>.
/// </summary>
public abstract class WindowEvent
{
    /// <summary>
    ///     Initializes a <see cref="WindowEvent"/> case.
    /// </summary>
    protected WindowEvent()
    {
    }

    /// <summary>
    ///     Raised when the window's logical size, physical framebuffer size, or DPI scale changes.
    /// </summary>
    public sealed class Resized : WindowEvent
    {
        /// <summary>
        ///     Updated logical window dimensions in compositor points.
        /// </summary>
        public required PixelSize LogicalSize { get; init; }

        /// <summary>
        ///     Updated physical framebuffer dimensions in pixels.
        /// </summary>
        public required PixelSize PhysicalSize { get; init; }

        /// <summary>
        ///     Updated logical-to-physical DPI scale factor.
        /// </summary>
        public required float DpiScale { get; init; }
    }

    /// <summary>
    ///     Raised when the window transitions between normal, maximized, minimized, or fullscreen states.
    /// </summary>
    public sealed class StateChanged : WindowEvent
    {
        /// <summary>
        ///     New presentation state reported by the compositor.
        /// </summary>
        public required WindowState State { get; init; }
    }

    /// <summary>
    ///     Raised when the window gains or loses keyboard input focus.
    /// </summary>
    public sealed class FocusChanged : WindowEvent
    {
        /// <summary>
        ///     <see langword="true"/> when the window gained focus; <see langword="false"/> when it lost focus.
        /// </summary>
        public required bool IsFocused { get; init; }
    }

    /// <summary>
    ///     Raised when the window surface requires a full repaint (for example after initial configure or buffer reallocation).
    /// </summary>
    public sealed class Exposed : WindowEvent
    {
    }

    /// <summary>
    ///     Raised when the user or compositor requests closing the window.
    /// </summary>
    public sealed class CloseRequested : WindowEvent
    {
    }

    /// <summary>
    ///     Raised when a logical keyboard key is pressed or auto-repeated.
    /// </summary>
    public sealed class KeyDown : WindowEvent
    {
        /// <summary>
        ///     Logical key identifier.
        /// </summary>
        public required WindowKey Key { get; init; }

        /// <summary>
        ///     Modifier keys held when the key was pressed.
        /// </summary>
        public required WindowKeyModifiers Modifiers { get; init; }

        /// <summary>
        ///     <see langword="true"/> if this event came from key auto-repeat rather than an initial physical press.
        /// </summary>
        public bool IsRepeat { get; init; }
    }

    /// <summary>
    ///     Raised when a logical keyboard key is released.
    /// </summary>
    public sealed class KeyUp : WindowEvent
    {
        /// <summary>
        ///     Logical key identifier.
        /// </summary>
        public required WindowKey Key { get; init; }

        /// <summary>
        ///     Modifier keys active after the key release.
        /// </summary>
        public required WindowKeyModifiers Modifiers { get; init; }
    }

    /// <summary>
    ///     Raised when keyboard or input-method processing commits UTF-16 text characters.
    /// </summary>
    public sealed class TextInput : WindowEvent
    {
        /// <summary>
        ///     Committed UTF-16 text string.
        /// </summary>
        public required string Text { get; init; }
    }

    /// <summary>
    ///     Raised when the pointer enters the window surface at physical pixel coordinates.
    /// </summary>
    public sealed class PointerEnter : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }
    }

    /// <summary>
    ///     Raised when the pointer leaves the window surface.
    /// </summary>
    public sealed class PointerLeave : WindowEvent
    {
    }

    /// <summary>
    ///     Raised when the pointer moves inside the window surface in physical pixel coordinates.
    /// </summary>
    public sealed class PointerMove : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }

        /// <summary>
        ///     <see langword="true"/> while the primary pointer button is held down during motion.
        /// </summary>
        public required bool PrimaryButtonHeld { get; init; }
    }

    /// <summary>
    ///     Raised when a pointer button is pressed inside the window surface.
    /// </summary>
    public sealed class PointerButtonDown : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }

        /// <summary>
        ///     Logical pointer button pressed.
        /// </summary>
        public required PointerButton Button { get; init; }

        /// <summary>
        ///     Consecutive multi-click count (<c>1</c> for single click, <c>2</c> for double click, <c>3</c> for triple click).
        /// </summary>
        public required int ClickCount { get; init; }

        /// <summary>
        ///     Modifier keys held during the button press.
        /// </summary>
        public required WindowKeyModifiers Modifiers { get; init; }
    }

    /// <summary>
    ///     Raised when a pointer button is released.
    /// </summary>
    public sealed class PointerButtonUp : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }

        /// <summary>
        ///     Logical pointer button released.
        /// </summary>
        public required PointerButton Button { get; init; }
    }

    /// <summary>
    ///     Raised when a scroll wheel or touchpad scroll gesture occurs over the window surface.
    /// </summary>
    public sealed class PointerWheel : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }

        /// <summary>
        ///     Vertical scroll delta in standard wheel ticks (positive scrolls up; negative scrolls down).
        /// </summary>
        public required float DeltaY { get; init; }

        /// <summary>
        ///     Horizontal scroll delta in standard wheel ticks (positive scrolls right; negative scrolls left).
        /// </summary>
        public float DeltaX { get; init; }

        /// <summary>
        ///     Modifier keys held during scrolling.
        /// </summary>
        public WindowKeyModifiers Modifiers { get; init; } = WindowKeyModifiers.None;
    }

    /// <summary>
    ///     Raised when external files, URIs, or plain text are dropped onto the window via drag-and-drop.
    /// </summary>
    public sealed class DataDropped : WindowEvent
    {
        /// <summary>
        ///     Physical horizontal drop coordinate in pixels.
        /// </summary>
        public required int X { get; init; }

        /// <summary>
        ///     Physical vertical drop coordinate in pixels.
        /// </summary>
        public required int Y { get; init; }

        /// <summary>
        ///     Dropped file or web URIs parsed from <c>text/uri-list</c>, or empty when only plain text was dropped.
        /// </summary>
        public required IReadOnlyList<string> Uris { get; init; }

        /// <summary>
        ///     Dropped plain UTF-8 text payload when present; otherwise <see langword="null"/>.
        /// </summary>
        public string? Text { get; init; }
    }

    /// <summary>
    ///     Raised when <see cref="IWindowEventSource.Wake"/> interrupts the event loop from another thread.
    /// </summary>
    public sealed class Wakeup : WindowEvent
    {
    }
}
