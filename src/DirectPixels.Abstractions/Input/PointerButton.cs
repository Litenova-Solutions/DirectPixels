namespace DirectPixels.Abstractions.Input;

/// <summary>
///     Logical mouse or pointer button identifier reported by pointer button events.
/// </summary>
public enum PointerButton : byte
{
    /// <summary>
    ///     Primary (typically left) mouse button.
    /// </summary>
    Primary = 1,

    /// <summary>
    ///     Middle (scroll wheel click) mouse button.
    /// </summary>
    Middle = 2,

    /// <summary>
    ///     Secondary (typically right) mouse button.
    /// </summary>
    Secondary = 3,

    /// <summary>
    ///     Navigation back side button (X1).
    /// </summary>
    Back = 4,

    /// <summary>
    ///     Navigation forward side button (X2).
    /// </summary>
    Forward = 5,
}
