namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Immutable integer width and height pair in logical points or physical pixels.
/// </summary>
/// <param name="Width">Horizontal extent.</param>
/// <param name="Height">Vertical extent.</param>
public readonly record struct PixelSize(int Width, int Height)
{
    /// <summary>
    ///     Zero-sized extent <c>(0, 0)</c>.
    /// </summary>
    public static PixelSize Empty => default;

    /// <summary>
    ///     Indicates whether both <see cref="Width"/> and <see cref="Height"/> are strictly positive.
    /// </summary>
    public bool IsValid => Width > 0 && Height > 0;
}
