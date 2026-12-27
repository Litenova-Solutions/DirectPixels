using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Owns the active managed or unmanaged BGRA8888 framebuffer binding, scissor clip bounds, and accumulated damage region.
/// </summary>
internal sealed unsafe class FramebufferTarget
{
    /// <summary>
    ///     Bound managed pixel array when rendering offscreen; <see langword="null"/> when bound to unmanaged memory.
    /// </summary>
    private uint[]? _managedBuffer;

    /// <summary>
    ///     Bound unmanaged pixel pointer when rendering into shared memory or a DIB section; <see langword="null"/> when managed.
    /// </summary>
    private uint* _unmanagedBuffer;

    /// <summary>
    ///     Active accumulated damage region since the last presentation commit.
    /// </summary>
    private PixelRect _damageRect;

    /// <summary>
    ///     Active scissor clip rectangle, or <see langword="null"/> when unclipped.
    /// </summary>
    private PixelRect? _clipRect;

    /// <summary>
    ///     Bound framebuffer width in physical pixels.
    /// </summary>
    public int Width { get; private set; }

    /// <summary>
    ///     Bound framebuffer height in physical pixels.
    /// </summary>
    public int Height { get; private set; }

    /// <summary>
    ///     Row stride in 32-bit pixels.
    /// </summary>
    public int StridePixels { get; private set; }

    /// <summary>
    ///     Active scissor clip rectangle, or <see langword="null"/> when clipping is unrestricted.
    /// </summary>
    public PixelRect? ClipRect => _clipRect;

    /// <summary>
    ///     Managed buffer reference when bound to a managed array; otherwise <see langword="null"/>.
    /// </summary>
    public uint[]? ManagedBuffer => _managedBuffer;

    /// <summary>
    ///     Unmanaged pointer when bound to native memory; otherwise <see langword="null"/>.
    /// </summary>
    public uint* UnmanagedBuffer => _unmanagedBuffer;

    /// <summary>
    ///     Binds an unmanaged BGRA8888 pixel buffer and marks the full surface damaged.
    /// </summary>
    /// <param name="pixels">Non-zero pointer to the first pixel.</param>
    /// <param name="width">Framebuffer width in pixels.</param>
    /// <param name="height">Framebuffer height in pixels.</param>
    /// <param name="stridePixels">Row pitch in pixels.</param>
    public void BindUnmanaged(nint pixels, int width, int height, int stridePixels)
    {
        if (pixels == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), "Pixel buffer pointer must not be zero.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (stridePixels < width)
        {
            throw new ArgumentOutOfRangeException(nameof(stridePixels), "Stride must be at least the framebuffer width.");
        }

        _managedBuffer = null;
        _unmanagedBuffer = (uint*)pixels;
        StridePixels = stridePixels;
        Width = width;
        Height = height;
        _clipRect = null;
        MarkFullDamage();
    }

    /// <summary>
    ///     Binds a managed BGRA8888 pixel array and marks the full surface damaged.
    /// </summary>
    /// <param name="pixels">Backing pixel array.</param>
    /// <param name="width">Framebuffer width in pixels.</param>
    /// <param name="height">Framebuffer height in pixels.</param>
    public void BindManaged(uint[] pixels, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (pixels.Length < (long)width * height)
        {
            throw new ArgumentException("Managed pixel buffer is too small for the requested dimensions.", nameof(pixels));
        }

        _unmanagedBuffer = null;
        _managedBuffer = pixels;
        StridePixels = width;
        Width = width;
        Height = height;
        _clipRect = null;
        MarkFullDamage();
    }

    /// <summary>
    ///     Applies or clears the active scissor clip rectangle.
    /// </summary>
    /// <param name="clipRect">Clip rectangle in physical pixels, or <see langword="null"/> to clear clipping.</param>
    public void SetClip(PixelRect? clipRect)
    {
        if (clipRect is { } rect)
        {
            _clipRect = rect.Intersect(new PixelRect(0, 0, Width, Height));
            return;
        }

        _clipRect = null;
    }

    /// <summary>
    ///     Intersects <paramref name="rect"/> with the framebuffer bounds and any active scissor clip.
    /// </summary>
    /// <param name="rect">Candidate draw rectangle.</param>
    /// <returns>Clipped destination rectangle, or <see cref="PixelRect.Empty"/> when fully clipped out.</returns>
    public PixelRect ClipToBounds(PixelRect rect)
    {
        PixelRect bounds = _clipRect ?? new PixelRect(0, 0, Width, Height);
        return rect.Intersect(bounds);
    }

    /// <summary>
    ///     Expands the accumulated damage rectangle to include <paramref name="rect"/>.
    /// </summary>
    /// <param name="rect">Newly painted pixel rectangle.</param>
    public void RecordDamage(PixelRect rect)
        => _damageRect = _damageRect.Union(rect);

    /// <summary>
    ///     Marks the entire bound framebuffer as damaged.
    /// </summary>
    public void MarkFullDamage()
        => _damageRect = Width > 0 && Height > 0 ? new PixelRect(0, 0, Width, Height) : PixelRect.Empty;

    /// <summary>
    ///     Returns and resets the accumulated damage rectangle.
    /// </summary>
    /// <returns>The accumulated damage rectangle.</returns>
    public PixelRect ConsumeDamageRect()
    {
        PixelRect damage = _damageRect;
        _damageRect = PixelRect.Empty;
        return damage;
    }

    /// <summary>
    ///     Detaches all buffer bindings and resets geometry to zero.
    /// </summary>
    public void Reset()
    {
        _managedBuffer = null;
        _unmanagedBuffer = null;
        Width = 0;
        Height = 0;
        StridePixels = 0;
        _clipRect = null;
        _damageRect = PixelRect.Empty;
    }
}
