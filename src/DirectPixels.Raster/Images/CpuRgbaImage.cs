using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Images;

/// <summary>
///     Tightly packed RGBA8888 CPU image storing four bytes (R, G, B, A) per pixel in row-major order.
/// </summary>
internal sealed class CpuRgbaImage
{
    /// <summary>
    ///     Allocates a zero-initialized RGBA8888 image with the requested dimensions.
    /// </summary>
    /// <param name="width">Image width in pixels; must be strictly positive.</param>
    /// <param name="height">Image height in pixels; must be strictly positive.</param>
    public CpuRgbaImage(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        Pixels = new byte[checked(width * height * 4)];
    }

    /// <summary>
    ///     Image width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    ///     Image height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    ///     Backing tightly packed RGBA8888 byte buffer.
    /// </summary>
    public byte[] Pixels { get; }

    /// <summary>
    ///     Copies straight-alpha RGBA8888 rows from <paramref name="rgbaPixels"/> into <paramref name="rect"/>, clipping to image bounds.
    /// </summary>
    /// <param name="rect">Target rectangle in image coordinates.</param>
    /// <param name="rgbaPixels">Source RGBA8888 byte span.</param>
    /// <param name="strideBytes">Row stride in bytes of <paramref name="rgbaPixels"/>.</param>
    public void UpdateSubRect(PixelRect rect, ReadOnlySpan<byte> rgbaPixels, int strideBytes)
    {
        if (rect.IsEmpty || strideBytes <= 0)
        {
            return;
        }

        int dstX0 = Math.Max(0, rect.X);
        int dstY0 = Math.Max(0, rect.Y);
        int dstX1 = Math.Min(Width, rect.Right);
        int dstY1 = Math.Min(Height, rect.Bottom);
        if (dstX1 <= dstX0 || dstY1 <= dstY0)
        {
            return;
        }

        int srcX0 = dstX0 - rect.X;
        int srcY0 = dstY0 - rect.Y;
        int rowBytes = (dstX1 - dstX0) * 4;

        for (int y = dstY0; y < dstY1; y++)
        {
            long srcOffset = ((long)(srcY0 + (y - dstY0)) * strideBytes) + ((long)srcX0 * 4);
            long dstOffset = (((long)y * Width) + dstX0) * 4;
            if (srcOffset < 0 || srcOffset + rowBytes > rgbaPixels.Length)
            {
                return;
            }

            rgbaPixels.Slice((int)srcOffset, rowBytes).CopyTo(Pixels.AsSpan((int)dstOffset, rowBytes));
        }
    }
}
