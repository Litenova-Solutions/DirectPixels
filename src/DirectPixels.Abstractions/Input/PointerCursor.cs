namespace DirectPixels.Abstractions.Input;

/// <summary>
///     Standard desktop pointer cursor shapes applied through <see cref="Windowing.IWindowChrome.SetCursor"/>.
/// </summary>
public enum PointerCursor : byte
{
    /// <summary>
    ///     Default pointer arrow.
    /// </summary>
    Arrow = 0,

    /// <summary>
    ///     Text selection I-beam.
    /// </summary>
    IBeam = 1,

    /// <summary>
    ///     Interactive clickable hand pointer.
    /// </summary>
    Hand = 2,

    /// <summary>
    ///     Horizontal east-west resize arrows.
    /// </summary>
    ResizeHorizontal = 3,

    /// <summary>
    ///     Vertical north-south resize arrows.
    /// </summary>
    ResizeVertical = 4,

    /// <summary>
    ///     Diagonal northwest-southeast resize arrows.
    /// </summary>
    ResizeTopLeftBottomRight = 5,

    /// <summary>
    ///     Diagonal northeast-southwest resize arrows.
    /// </summary>
    ResizeTopRightBottomLeft = 6,
}
