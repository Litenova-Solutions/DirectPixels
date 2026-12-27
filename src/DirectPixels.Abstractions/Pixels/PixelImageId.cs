namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Opaque typed identifier for an RGBA8888 image or atlas texture managed by an <see cref="IPixelImageStore"/>.
/// </summary>
/// <param name="Value">Positive handle allocated by the image store; zero denotes an invalid handle.</param>
public readonly record struct PixelImageId(int Value)
{
    /// <summary>
    ///     Invalid handle representing the absence of an image.
    /// </summary>
    public static PixelImageId Invalid => default;

    /// <summary>
    ///     Indicates whether this identifier refers to a valid allocated slot (<c>Value &gt; 0</c>).
    /// </summary>
    public bool IsValid => Value > 0;
}
