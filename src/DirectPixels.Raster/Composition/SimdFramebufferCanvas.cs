using DirectPixels.Abstractions.Pixels;
using DirectPixels.Raster.Abstractions;
using DirectPixels.Raster.Images;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Thin CPU framebuffer canvas coordinating <see cref="FramebufferTarget"/>, <see cref="CpuImageStore"/>, and SIMD/bilinear blitters.
/// </summary>
internal sealed unsafe class SimdFramebufferCanvas : IRasterCanvas
{
    /// <summary>
    ///     Active framebuffer binding, clip rectangle, and damage tracker.
    /// </summary>
    private readonly FramebufferTarget _target = new();

    /// <summary>
    ///     Texture and glyph atlas image store owned by this canvas.
    /// </summary>
    private readonly CpuImageStore _images = new();

    /// <summary>
    ///     SIMD solid-fill and straight-alpha row blender.
    /// </summary>
    private readonly SimdSolidBlender _solidBlender = new();

    /// <summary>
    ///     Tinted RGBA8888 alpha-mask blitter.
    /// </summary>
    private readonly TintedMaskBlitter _maskBlitter = new();

    /// <summary>
    ///     Direct caller-owned BGRA8888 pixel span blitter.
    /// </summary>
    private readonly RawPixelBlitter _rawBlitter = new();

    /// <inheritdoc />
    public int Width => _target.Width;

    /// <inheritdoc />
    public int Height => _target.Height;

    /// <inheritdoc />
    public PixelRect? ClipRect => _target.ClipRect;

    /// <inheritdoc />
    public IPixelImageStore Images => _images;

    /// <inheritdoc />
    public void BindUnmanagedBuffer(nint pixels, int width, int height, int stridePixels)
        => _target.BindUnmanaged(pixels, width, height, stridePixels);

    /// <inheritdoc />
    public void BindManagedBuffer(uint[] pixels, int width, int height)
        => _target.BindManaged(pixels, width, height);

    /// <inheritdoc />
    public PixelRect ConsumeDamageRect()
        => _target.ConsumeDamageRect();

    /// <inheritdoc />
    public void MarkFullDamage()
        => _target.MarkFullDamage();

    /// <inheritdoc />
    public void Clear(PixelColor color)
    {
        _target.SetClip(null);
        if (_target.Width <= 0 || _target.Height <= 0)
        {
            return;
        }

        uint bgra = color.ToBgra32() | 0xFF000000u;
        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                ClearRows(basePtr, bgra);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            ClearRows(_target.UnmanagedBuffer, bgra);
        }

        _target.MarkFullDamage();
    }

    /// <inheritdoc />
    public void SetClip(PixelRect? clipRect)
        => _target.SetClip(clipRect);

    /// <inheritdoc />
    public void FillRect(int x, int y, int width, int height, PixelColor color)
    {
        if (color.Alpha == 0 || width <= 0 || height <= 0)
        {
            return;
        }

        PixelRect clipped = _target.ClipToBounds(new PixelRect(x, y, width, height));
        if (clipped.IsEmpty)
        {
            return;
        }

        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                FillRectRows(basePtr, clipped, color);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            FillRectRows(_target.UnmanagedBuffer, clipped, color);
        }

        _target.RecordDamage(clipped);
    }

    /// <inheritdoc />
    public void BlitTintedMask(
        PixelImageId image,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelColor tint,
        bool flipX = false,
        bool flipY = false)
    {
        if (tint.Alpha == 0 || srcRect.IsEmpty || dstRect.IsEmpty || !_images.TryGet(image, out CpuRgbaImage? cpuImage) || cpuImage is null)
        {
            return;
        }

        PixelRect clipped = _target.ClipToBounds(dstRect);
        if (clipped.IsEmpty)
        {
            return;
        }

        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                _maskBlitter.Blit(basePtr, _target.StridePixels, cpuImage, srcRect, dstRect, clipped, tint, flipX, flipY);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            _maskBlitter.Blit(_target.UnmanagedBuffer, _target.StridePixels, cpuImage, srcRect, dstRect, clipped, tint, flipX, flipY);
        }

        _target.RecordDamage(clipped);
    }

    /// <inheritdoc />
    public void BlitImage(PixelImageId image, PixelRect srcRect, PixelRect dstRect)
    {
        if (srcRect.IsEmpty || dstRect.IsEmpty || !_images.TryGet(image, out CpuRgbaImage? cpuImage) || cpuImage is null)
        {
            return;
        }

        PixelRect clipped = _target.ClipToBounds(dstRect);
        if (clipped.IsEmpty)
        {
            return;
        }

        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                BilinearImageBlitter.Blit(basePtr, _target.StridePixels, cpuImage, srcRect, dstRect, clipped);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            BilinearImageBlitter.Blit(_target.UnmanagedBuffer, _target.StridePixels, cpuImage, srcRect, dstRect, clipped);
        }

        _target.RecordDamage(clipped);
    }

    /// <inheritdoc />
    public void BlitBgraPixels(ReadOnlySpan<uint> bgraPixels, int stridePixels, PixelRect dstRect, bool blendAlpha = false)
    {
        if (dstRect.IsEmpty || stridePixels < dstRect.Width)
        {
            return;
        }

        PixelRect clipped = _target.ClipToBounds(dstRect);
        if (clipped.IsEmpty)
        {
            return;
        }

        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                _rawBlitter.Blit(basePtr, _target.StridePixels, bgraPixels, stridePixels, dstRect, clipped, blendAlpha);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            _rawBlitter.Blit(_target.UnmanagedBuffer, _target.StridePixels, bgraPixels, stridePixels, dstRect, clipped, blendAlpha);
        }

        _target.RecordDamage(clipped);
    }

    /// <inheritdoc />
    public void CopyRgb24To(Span<byte> destinationRgb24)
    {
        if (_target.ManagedBuffer is { } managed)
        {
            fixed (uint* basePtr = managed)
            {
                PixelMath.CopyBgraToRgb24(basePtr, _target.Width, _target.Height, _target.StridePixels, destinationRgb24);
            }
        }
        else if (_target.UnmanagedBuffer != null)
        {
            PixelMath.CopyBgraToRgb24(_target.UnmanagedBuffer, _target.Width, _target.Height, _target.StridePixels, destinationRgb24);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _images.Clear();
        _target.Reset();
    }

    /// <summary>
    ///     Fills every framebuffer row with an opaque packed BGRA8888 color.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pointer.</param>
    /// <param name="bgra">Packed opaque BGRA8888 color.</param>
    private void ClearRows(uint* basePtr, uint bgra)
    {
        if (_target.StridePixels == _target.Width)
        {
            _solidBlender.FillSpanOpaque(basePtr, _target.Width * _target.Height, bgra);
            return;
        }

        for (int y = 0; y < _target.Height; y++)
        {
            _solidBlender.FillSpanOpaque(basePtr + (y * _target.StridePixels), _target.Width, bgra);
        }
    }

    /// <summary>
    ///     Fills or blends each row of <paramref name="rect"/> using <see cref="_solidBlender"/>.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pointer.</param>
    /// <param name="rect">Clipped destination rectangle.</param>
    /// <param name="color">Fill color and alpha opacity.</param>
    private void FillRectRows(uint* basePtr, PixelRect rect, PixelColor color)
    {
        for (int y = rect.Y; y < rect.Bottom; y++)
        {
            uint* row = basePtr + (y * _target.StridePixels) + rect.X;
            _solidBlender.BlendSpanSolid(row, rect.Width, color.Red, color.Green, color.Blue, color.Alpha);
        }
    }
}
