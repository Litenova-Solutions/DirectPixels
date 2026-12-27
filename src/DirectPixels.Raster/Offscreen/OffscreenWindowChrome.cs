using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Raster.Offscreen;

/// <summary>
///     In-memory <see cref="IWindowChrome"/> recording title, cursor, frame mode, hit-test classifier, and window state transitions for headless windows.
/// </summary>
internal sealed class OffscreenWindowChrome : IWindowChrome
{
    /// <summary>
    ///     Event sink notified when state transitions occur.
    /// </summary>
    private readonly OffscreenEventSource _events;

    /// <summary>
    ///     Current presentation state of the offscreen window.
    /// </summary>
    private WindowState _state = WindowState.Normal;

    /// <summary>
    ///     Initializes chrome state from creation options.
    /// </summary>
    /// <param name="options">Initial window options.</param>
    /// <param name="events">Event source notified on state changes.</param>
    public OffscreenWindowChrome(WindowOptions options, OffscreenEventSource events)
    {
        Title = options.Title;
        UseNativeFrame = options.UseNativeFrame;
        _events = events;
    }

    /// <summary>
    ///     Current window title.
    /// </summary>
    public string Title { get; private set; }

    /// <summary>
    ///     Current pointer cursor shape.
    /// </summary>
    public PointerCursor Cursor { get; private set; }

    /// <summary>
    ///     Whether native server-side decorations are requested.
    /// </summary>
    public bool UseNativeFrame { get; private set; }

    /// <summary>
    ///     Active borderless hit-test classifier, if any.
    /// </summary>
    public IWindowHitTestClassifier? HitTestClassifier { get; private set; }

    /// <summary>
    ///     Current window presentation state.
    /// </summary>
    public WindowState State => _state;

    /// <inheritdoc />
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        Title = title;
    }

    /// <inheritdoc />
    public void SetCursor(PointerCursor cursor)
        => Cursor = cursor;

    /// <inheritdoc />
    public void SetNativeFrame(bool useNativeFrame)
        => UseNativeFrame = useNativeFrame;

    /// <inheritdoc />
    public void SetHitTestClassifier(IWindowHitTestClassifier? classifier)
        => HitTestClassifier = classifier;

    /// <inheritdoc />
    public void Minimize()
        => TransitionState(WindowState.Minimized);

    /// <inheritdoc />
    public void ToggleMaximize()
        => TransitionState(_state == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);

    /// <inheritdoc />
    public void RequestActivation()
        => _events.Enqueue(new WindowEvent.FocusChanged { IsFocused = true });

    /// <summary>
    ///     Updates <see cref="_state"/> and enqueues a <see cref="WindowEvent.StateChanged"/> notification when the state changes.
    /// </summary>
    /// <param name="nextState">Target window presentation state.</param>
    private void TransitionState(WindowState nextState)
    {
        if (_state == nextState)
        {
            return;
        }

        _state = nextState;
        _events.Enqueue(new WindowEvent.StateChanged { State = nextState });
    }
}
