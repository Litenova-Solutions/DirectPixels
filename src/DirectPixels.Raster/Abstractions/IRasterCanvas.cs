using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Abstractions;

/// <summary>
///     Backend-facing extension of <see cref="IPixelCanvas"/> allowing OS display backends to bind managed or unmanaged BGRA8888 backbuffers and consume damage regions.
/// </summary>
public interface IRasterCanvas : IPixelCanvas, IDisposable
{
    /// <summary>
    ///     Binds this canvas to an unmanaged little-endian BGRA8888 pixel buffer (such as a Wayland <c>wl_shm</c> mapping or Win32 DIB section).
    /// </summary>
    /// <param name="pixels">Non-zero pointer to the first pixel of the top-left row.</param>
    /// <param name="width">Framebuffer width in physical pixels; must be strictly positive.</param>
    /// <param name="height">Framebuffer height in physical pixels; must be strictly positive.</param>
    /// <param name="stridePixels">Row pitch in 32-bit pixels; must be greater than or equal to <paramref name="width"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="pixels"/> is zero, dimensions are non-positive, or <paramref name="stridePixels"/> is less than <paramref name="width"/>.</exception>
    void BindUnmanagedBuffer(nint pixels, int width, int height, int stridePixels);

    /// <summary>
    ///     Binds this canvas to a managed little-endian BGRA8888 pixel array.
    /// </summary>
    /// <param name="pixels">Backing pixel array with length at least <c>width * height</c>.</param>
    /// <param name="width">Framebuffer width in physical pixels; must be strictly positive.</param>
    /// <param name="height">Framebuffer height in physical pixels; must be strictly positive.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="pixels"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="width"/> or <paramref name="height"/> is non-positive.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="pixels"/> is shorter than <c>width * height</c>.</exception>
    void BindManagedBuffer(uint[] pixels, int width, int height);

    /// <summary>
    ///     Returns the accumulated damaged region since the previous call and resets damage tracking to <see cref="PixelRect.Empty"/>.
    /// </summary>
    /// <returns>The damaged pixel rectangle to commit to the compositor.</returns>
    PixelRect ConsumeDamageRect();

    /// <summary>
    ///     Marks the entire bound framebuffer as damaged so the next presentation updates every pixel.
    /// </summary>
    void MarkFullDamage();
}
