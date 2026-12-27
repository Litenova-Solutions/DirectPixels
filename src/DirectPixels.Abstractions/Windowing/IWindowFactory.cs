namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Entry point for probing backend availability and creating <see cref="IWindow"/> instances on a specific display platform.
/// </summary>
public interface IWindowFactory
{
    /// <summary>
    ///     Human-readable name of the backend provided by this factory (for example <c>Linux (Wayland SHM)</c>).
    /// </summary>
    string BackendName { get; }

    /// <summary>
    ///     Indicates whether this backend can run in the current OS session without throwing on native library lookup.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    ///     Creates and initializes a ready-to-draw <see cref="IWindow"/> configured with <paramref name="options"/>.
    /// </summary>
    /// <param name="options">Initial title, application ID, logical dimensions, and decoration preferences.</param>
    /// <returns>The initialized window instance owned by the caller.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the underlying display server connection or window creation fails.</exception>
    IWindow CreateWindow(WindowOptions options);
}
