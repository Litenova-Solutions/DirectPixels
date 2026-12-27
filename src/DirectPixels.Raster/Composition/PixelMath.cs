using System.Runtime.CompilerServices;
using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Stateless integer pixel arithmetic, 1:1 blit mapping, and BGRA-to-RGB24 conversion helpers for hot raster loops.
/// </summary>
internal static unsafe class PixelMath
{
    /// <summary>
    ///     Computes exact truncating integer division by <c>255</c> for values in <c>[0, 65535]</c>.
    /// </summary>
    /// <param name="value">Dividend value.</param>
    /// <returns>Exact integer quotient <c>value / 255</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Div255(int value)
        => (value + 1 + (value >> 8)) >> 8;

    /// <summary>
    ///     Computes exact normalized 8-bit channel multiplication <c>(left * right) / 255</c>.
    /// </summary>
    /// <param name="left">First 8-bit channel value.</param>
    /// <param name="right">Second 8-bit channel value.</param>
    /// <returns>Normalized product in <c>[0, 255]</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Mul255(int left, int right)
        => Div255(left * right);

    /// <summary>
    ///     Straight-alpha blends a single RGB+A source pixel onto an opaque BGRA8888 destination pixel.
    /// </summary>
    /// <param name="dstPtr">Pointer to the destination BGRA8888 pixel.</param>
    /// <param name="srcRed">Source red channel (0..255).</param>
    /// <param name="srcGreen">Source green channel (0..255).</param>
    /// <param name="srcBlue">Source blue channel (0..255).</param>
    /// <param name="srcAlpha">Source alpha channel (0..255).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void BlendPixel(uint* dstPtr, int srcRed, int srcGreen, int srcBlue, int srcAlpha)
    {
        if (srcAlpha <= 0)
        {
            return;
        }

        if (srcAlpha >= 255)
        {
            *dstPtr = (uint)srcBlue | ((uint)srcGreen << 8) | ((uint)srcRed << 16) | 0xFF000000u;
            return;
        }

        uint dst = *dstPtr;
        int invAlpha = 255 - srcAlpha;
        int outBlue = Div255((srcBlue * srcAlpha) + ((int)(dst & 0xFFu) * invAlpha));
        int outGreen = Div255((srcGreen * srcAlpha) + ((int)((dst >> 8) & 0xFFu) * invAlpha));
        int outRed = Div255((srcRed * srcAlpha) + ((int)((dst >> 16) & 0xFFu) * invAlpha));
        *dstPtr = (uint)outBlue | ((uint)outGreen << 8) | ((uint)outRed << 16) | 0xFF000000u;
    }

    /// <summary>
    ///     Computes the clipped source and destination coordinates for an unscaled 1:1 rectangle blit.
    /// </summary>
    /// <param name="validSrc">Source bounds clamped to the image dimensions.</param>
    /// <param name="srcRect">Requested source rectangle.</param>
    /// <param name="dstRect">Requested destination rectangle.</param>
    /// <param name="clippedDst">Destination rectangle clipped against framebuffer and scissor bounds.</param>
    /// <param name="srcX">Resolved source X origin.</param>
    /// <param name="srcY">Resolved source Y origin.</param>
    /// <param name="dstX">Resolved destination X origin.</param>
    /// <param name="dstY">Resolved destination Y origin.</param>
    /// <param name="width">Resolved blit width in pixels.</param>
    /// <param name="height">Resolved blit height in pixels.</param>
    /// <returns><see langword="true"/> when at least one pixel remains inside both bounds; otherwise <see langword="false"/>.</returns>
    public static bool TryGetOneToOneMapping(
        PixelRect validSrc,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst,
        out int srcX,
        out int srcY,
        out int dstX,
        out int dstY,
        out int width,
        out int height)
    {
        srcX = srcRect.X + (clippedDst.X - dstRect.X);
        srcY = srcRect.Y + (clippedDst.Y - dstRect.Y);
        dstX = clippedDst.X;
        dstY = clippedDst.Y;
        width = clippedDst.Width;
        height = clippedDst.Height;

        if (srcX < validSrc.X)
        {
            int delta = validSrc.X - srcX;
            srcX = validSrc.X;
            dstX += delta;
            width -= delta;
        }

        if (srcY < validSrc.Y)
        {
            int delta = validSrc.Y - srcY;
            srcY = validSrc.Y;
            dstY += delta;
            height -= delta;
        }

        if (srcX + width > validSrc.Right)
        {
            width = validSrc.Right - srcX;
        }

        if (srcY + height > validSrc.Bottom)
        {
            height = validSrc.Bottom - srcY;
        }

        return width > 0 && height > 0;
    }

    /// <summary>
    ///     Converts a strided BGRA8888 framebuffer into tightly packed RGB24 bytes (<c>R, G, B</c> per pixel).
    /// </summary>
    /// <param name="source">Pointer to the first BGRA8888 pixel.</param>
    /// <param name="width">Framebuffer width in pixels.</param>
    /// <param name="height">Framebuffer height in pixels.</param>
    /// <param name="stridePixels">Row stride in 32-bit pixels.</param>
    /// <param name="destinationRgb24">Destination buffer with length at least <c>width * height * 3</c>.</param>
    public static void CopyBgraToRgb24(uint* source, int width, int height, int stridePixels, Span<byte> destinationRgb24)
    {
        if (source == null || width <= 0 || height <= 0 || stridePixels < width)
        {
            return;
        }

        long needed = (long)width * height * 3;
        if (destinationRgb24.Length < needed)
        {
            throw new ArgumentException("Destination buffer is too small for the requested RGB24 region.", nameof(destinationRgb24));
        }

        int destIndex = 0;
        for (int y = 0; y < height; y++)
        {
            uint* row = source + (y * stridePixels);
            for (int x = 0; x < width; x++)
            {
                uint pixel = row[x];
                destinationRgb24[destIndex++] = (byte)((pixel >> 16) & 0xFFu);
                destinationRgb24[destIndex++] = (byte)((pixel >> 8) & 0xFFu);
                destinationRgb24[destIndex++] = (byte)(pixel & 0xFFu);
            }
        }
    }
}
