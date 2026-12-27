namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Immediate-mode 2D pixel drawing canvas operating in physical framebuffer coordinates.
/// </summary>
/// <remarks>
///     All drawing calls are clipped to the intersection of the active clip rectangle set by <see cref="SetClip"/> and the framebuffer bounds,
///     and are accumulated into the canvas damage region for minimal compositor presentation.
/// </remarks>
public interface IPixelCanvas
{
    /// <summary>
    ///     Current framebuffer width in physical pixels.
    /// </summary>
    int Width { get; }

    /// <summary>
    ///     Current framebuffer height in physical pixels.
    /// </summary>
    int Height { get; }

    /// <summary>
    ///     Active scissor clip rectangle, or <see langword="null"/> when drawing is clipped only to the full framebuffer.
    /// </summary>
    PixelRect? ClipRect { get; }

    /// <summary>
    ///     Image and atlas texture store bound to this canvas.
    /// </summary>
    IPixelImageStore Images { get; }

    /// <summary>
    ///     Fills the entire framebuffer with <paramref name="color"/> (forced opaque) and clears the active clip rectangle.
    /// </summary>
    /// <param name="color">Opaque backdrop color.</param>
    void Clear(PixelColor color);

    /// <summary>
    ///     Restricts subsequent draw calls to <paramref name="clipRect"/> intersected with the framebuffer, or resets clipping when <see langword="null"/>.
    /// </summary>
    /// <param name="clipRect">Clip rectangle in physical pixels, or <see langword="null"/> for the full canvas.</param>
    void SetClip(PixelRect? clipRect);

    /// <summary>
    ///     Fills a rectangle using straight-alpha blending onto the framebuffer.
    /// </summary>
    /// <param name="x">Left coordinate in physical pixels.</param>
    /// <param name="y">Top coordinate in physical pixels.</param>
    /// <param name="width">Width in physical pixels; non-positive values are ignored.</param>
    /// <param name="height">Height in physical pixels; non-positive values are ignored.</param>
    /// <param name="color">Fill color and alpha opacity.</param>
    void FillRect(int x, int y, int width, int height, PixelColor color);

    /// <summary>
    ///     Blits an uploaded RGBA8888 alpha mask or glyph atlas sub-rectangle modulated by <paramref name="tint"/>.
    /// </summary>
    /// <param name="image">Handle created through <see cref="Images"/>.</param>
    /// <param name="srcRect">Source sub-rectangle in image pixels.</param>
    /// <param name="dstRect">Destination rectangle in physical canvas pixels; supports 1:1 and scaled blits.</param>
    /// <param name="tint">Color and opacity multiplier applied to the mask pixels.</param>
    /// <param name="flipX">Mirrors source pixels horizontally when <see langword="true"/>.</param>
    /// <param name="flipY">Mirrors source pixels vertically when <see langword="true"/>.</param>
    void BlitTintedMask(
        PixelImageId image,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelColor tint,
        bool flipX = false,
        bool flipY = false);

    /// <summary>
    ///     Blits an uploaded RGBA8888 image onto the framebuffer using a fast 1:1 path or bilinear scaling when sizes differ.
    /// </summary>
    /// <param name="image">Handle created through <see cref="Images"/>.</param>
    /// <param name="srcRect">Source sub-rectangle in image pixels.</param>
    /// <param name="dstRect">Destination rectangle in physical canvas pixels.</param>
    void BlitImage(PixelImageId image, PixelRect srcRect, PixelRect dstRect);

    /// <summary>
    ///     Copies or alpha-blends caller-owned packed BGRA8888 pixels directly into <paramref name="dstRect"/> without allocating an image handle.
    /// </summary>
    /// <param name="bgraPixels">Row-major little-endian BGRA8888 source pixels.</param>
    /// <param name="stridePixels">Number of pixels between consecutive rows in <paramref name="bgraPixels"/>; must be at least <c>dstRect.Width</c>.</param>
    /// <param name="dstRect">Destination rectangle in physical canvas pixels.</param>
    /// <param name="blendAlpha">When <see langword="true"/>, blends source pixels using their alpha channel; when <see langword="false"/>, copies rows directly and forces alpha opaque.</param>
    void BlitBgraPixels(ReadOnlySpan<uint> bgraPixels, int stridePixels, PixelRect dstRect, bool blendAlpha = false);

    /// <summary>
    ///     Copies the current framebuffer into tightly packed RGB24 bytes (<c>R, G, B</c> per pixel) for screenshots or frame assertions.
    /// </summary>
    /// <param name="destinationRgb24">Destination buffer with length at least <c>Width * Height * 3</c>.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="destinationRgb24"/> is shorter than <c>Width * Height * 3</c>.</exception>
    void CopyRgb24To(Span<byte> destinationRgb24);
}
