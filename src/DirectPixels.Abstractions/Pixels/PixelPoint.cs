namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Immutable integer 2D coordinate pair in logical points or physical pixels, with origin at the top-left corner.
/// </summary>
/// <param name="X">Horizontal distance from the left edge.</param>
/// <param name="Y">Vertical distance from the top edge.</param>
public readonly record struct PixelPoint(int X, int Y)
{
    /// <summary>
    ///     Origin coordinate <c>(0, 0)</c>.
    /// </summary>
    public static PixelPoint Zero => default;
}
