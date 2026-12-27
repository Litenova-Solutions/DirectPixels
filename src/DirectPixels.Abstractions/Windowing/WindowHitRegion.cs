namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Interactive hit-test region inside a borderless window used to initiate native move or edge-resize operations.
/// </summary>
public enum WindowHitRegion : byte
{
    /// <summary>
    ///     Regular client content receiving pointer events normally.
    /// </summary>
    Normal = 0,

    /// <summary>
    ///     Draggable titlebar region that starts an interactive window move.
    /// </summary>
    Draggable = 1,

    /// <summary>
    ///     Top-left corner resize grip.
    /// </summary>
    ResizeTopLeft = 2,

    /// <summary>
    ///     Top edge resize grip.
    /// </summary>
    ResizeTop = 3,

    /// <summary>
    ///     Top-right corner resize grip.
    /// </summary>
    ResizeTopRight = 4,

    /// <summary>
    ///     Right edge resize grip.
    /// </summary>
    ResizeRight = 5,

    /// <summary>
    ///     Bottom-right corner resize grip.
    /// </summary>
    ResizeBottomRight = 6,

    /// <summary>
    ///     Bottom edge resize grip.
    /// </summary>
    ResizeBottom = 7,

    /// <summary>
    ///     Bottom-left corner resize grip.
    /// </summary>
    ResizeBottomLeft = 8,

    /// <summary>
    ///     Left edge resize grip.
    /// </summary>
    ResizeLeft = 9,
}
