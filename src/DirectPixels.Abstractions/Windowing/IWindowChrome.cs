using DirectPixels.Abstractions.Input;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Controls window chrome metadata, cursor shape, frame mode, and compositor state transitions for an <see cref="IWindow"/>.
/// </summary>
public interface IWindowChrome
{
    /// <summary>
    ///     Updates the title displayed by the compositor or taskbar.
    /// </summary>
    /// <param name="title">New window title text.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="title"/> is <see langword="null"/>.</exception>
    void SetTitle(string title);

    /// <summary>
    ///     Sets the active pointer cursor shape while the pointer is over the client surface.
    /// </summary>
    /// <param name="cursor">Desired standard cursor shape.</param>
    void SetCursor(PointerCursor cursor);

    /// <summary>
    ///     Switches between native compositor decorations (<see langword="true"/>) and borderless client-side chrome (<see langword="false"/>).
    /// </summary>
    /// <param name="useNativeFrame"><see langword="true"/> for native window borders and titlebar; <see langword="false"/> for borderless rendering.</param>
    void SetNativeFrame(bool useNativeFrame);

    /// <summary>
    ///     Registers or clears the hit-test classifier used for interactive drag and edge resize in borderless mode.
    /// </summary>
    /// <param name="classifier">Hit-test classifier, or <see langword="null"/> to disable custom borderless hit-testing.</param>
    void SetHitTestClassifier(IWindowHitTestClassifier? classifier);

    /// <summary>
    ///     Requests that the compositor minimize the window.
    /// </summary>
    void Minimize();

    /// <summary>
    ///     Toggles the window between normal and maximized states.
    /// </summary>
    void ToggleMaximize();

    /// <summary>
    ///     Requests that the compositor raise or draw user attention to the window (for example via <c>xdg_activation_v1</c> on Wayland).
    /// </summary>
    void RequestActivation();
}
