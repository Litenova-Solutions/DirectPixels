namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Manages uploaded RGBA8888 images and glyph or icon atlases owned by an <see cref="IPixelCanvas"/>.
/// </summary>
/// <remarks>
///     Identifiers returned by <see cref="Create"/> are valid only for the owning canvas until <see cref="Destroy"/> is called
///     or the owning window is disposed.
/// </remarks>
public interface IPixelImageStore
{
    /// <summary>
    ///     Allocates a zero-initialized RGBA8888 image buffer with the given dimensions.
    /// </summary>
    /// <param name="width">Image width in pixels; must be strictly positive.</param>
    /// <param name="height">Image height in pixels; must be strictly positive.</param>
    /// <returns>Typed identifier for the allocated image.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="width"/> or <paramref name="height"/> is less than or equal to zero.</exception>
    PixelImageId Create(int width, int height);

    /// <summary>
    ///     Copies straight-alpha RGBA8888 pixel bytes into a sub-rectangle of an existing image.
    /// </summary>
    /// <param name="image">Identifier returned by <see cref="Create"/>. Unknown or destroyed handles are ignored.</param>
    /// <param name="rect">Target sub-rectangle inside the image; portions outside the image bounds are clipped.</param>
    /// <param name="rgbaPixels">Row-major RGBA8888 pixel data (R, G, B, A byte order).</param>
    /// <param name="strideBytes">Byte distance between consecutive source rows; must be at least <c>rect.Width * 4</c> for full rows.</param>
    void Update(PixelImageId image, PixelRect rect, ReadOnlySpan<byte> rgbaPixels, int strideBytes);

    /// <summary>
    ///     Releases storage associated with <paramref name="image"/> and allows its slot to be reused.
    /// </summary>
    /// <param name="image">Identifier to release. Destroying an invalid or already-destroyed handle is a no-op.</param>
    void Destroy(PixelImageId image);
}
