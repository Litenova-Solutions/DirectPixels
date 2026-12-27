using System.Buffers;
using System.Runtime.CompilerServices;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Raster.Images;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     High-throughput RGBA8888 image blitter with a fast 1:1 path and parallel fixed-point bilinear scaling for larger regions.
/// </summary>
internal sealed unsafe class BilinearImageBlitter
{
    /// <summary>
    ///     Minimum destination pixel area before fanning row stripes across thread-pool workers.
    /// </summary>
    private const int ParallelPixelThreshold = 32_768;

    /// <summary>
    ///     Number of destination rows processed per parallel work stripe.
    /// </summary>
    private const int ParallelRowStripe = 16;

    /// <summary>
    ///     Blits <paramref name="srcRect"/> of <paramref name="image"/> onto <paramref name="clippedDst"/>.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="image">Source RGBA8888 image.</param>
    /// <param name="srcRect">Source sub-rectangle in image pixels.</param>
    /// <param name="dstRect">Unclipped destination rectangle.</param>
    /// <param name="clippedDst">Destination rectangle clipped against framebuffer and scissor bounds.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void Blit(
        uint* basePtr,
        int stridePixels,
        CpuRgbaImage image,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst)
    {
        PixelRect validSrc = srcRect.Intersect(new PixelRect(0, 0, image.Width, image.Height));
        if (validSrc.IsEmpty)
        {
            return;
        }

        if (srcRect.Width == dstRect.Width && srcRect.Height == dstRect.Height)
        {
            BlitUnscaled(basePtr, stridePixels, image, validSrc, srcRect, dstRect, clippedDst);
            return;
        }

        BlitScaled(basePtr, stridePixels, image, validSrc, srcRect, dstRect, clippedDst);
    }

    /// <summary>
    ///     Executes an unscaled 1:1 RGBA8888-to-BGRA8888 blit, parallelizing large regions across stripes.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="image">Source image.</param>
    /// <param name="validSrc">Clamped valid source bounds.</param>
    /// <param name="srcRect">Original source rectangle.</param>
    /// <param name="dstRect">Original destination rectangle.</param>
    /// <param name="clippedDst">Clipped destination rectangle.</param>
    private static void BlitUnscaled(
        uint* basePtr,
        int stridePixels,
        CpuRgbaImage image,
        PixelRect validSrc,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst)
    {
        if (!PixelMath.TryGetOneToOneMapping(validSrc, srcRect, dstRect, clippedDst, out int srcX, out int srcY, out int dstX, out int dstY, out int width, out int height))
        {
            return;
        }

        fixed (byte* srcBase = image.Pixels)
        {
            int srcStrideBytes = image.Width * 4;
            if (height >= ParallelRowStripe * 2
                && (long)width * height >= ParallelPixelThreshold
                && Environment.ProcessorCount > 1)
            {
                nint dstBaseAddr = (nint)basePtr;
                nint srcBaseAddr = (nint)srcBase;
                int stripeCount = (height + ParallelRowStripe - 1) / ParallelRowStripe;

                Parallel.For(0, stripeCount, stripe =>
                {
                    int r0 = stripe * ParallelRowStripe;
                    int r1 = Math.Min(height, r0 + ParallelRowStripe);
                    uint* dstPtr = (uint*)dstBaseAddr;
                    byte* srcPtr = (byte*)srcBaseAddr;
                    for (int row = r0; row < r1; row++)
                    {
                        uint* dstRow = dstPtr + (((dstY + row) * stridePixels) + dstX);
                        byte* srcRow = srcPtr + ((srcY + row) * srcStrideBytes) + (srcX * 4);
                        PixelRowBlitter.BlitRgbaRow1To1(dstRow, srcRow, width);
                    }
                });
            }
            else
            {
                for (int row = 0; row < height; row++)
                {
                    uint* dstRow = basePtr + (((dstY + row) * stridePixels) + dstX);
                    byte* srcRow = srcBase + ((srcY + row) * srcStrideBytes) + (srcX * 4);
                    PixelRowBlitter.BlitRgbaRow1To1(dstRow, srcRow, width);
                }
            }
        }
    }

    /// <summary>
    ///     Executes fixed-point bilinear scaling using pooled horizontal sample tables.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="image">Source image.</param>
    /// <param name="validSrc">Clamped valid source bounds.</param>
    /// <param name="srcRect">Original source rectangle.</param>
    /// <param name="dstRect">Original destination rectangle.</param>
    /// <param name="clippedDst">Clipped destination rectangle.</param>
    private static void BlitScaled(
        uint* basePtr,
        int stridePixels,
        CpuRgbaImage image,
        PixelRect validSrc,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst)
    {
        int dstW = clippedDst.Width;
        int dstH = clippedDst.Height;
        int[] x0Off = ArrayPool<int>.Shared.Rent(dstW);
        int[] x1Off = ArrayPool<int>.Shared.Rent(dstW);
        int[] wxArr = ArrayPool<int>.Shared.Rent(dstW);

        try
        {
            PrecomputeHorizontalMap(srcRect, dstRect, validSrc, clippedDst.X, dstW, x0Off, x1Off, wxArr);
            int imgStrideBytes = image.Width * 4;
            int minY = validSrc.Y;
            int maxY = validSrc.Bottom - 1;
            float invDstH = 1.0f / dstRect.Height;

            fixed (byte* srcBase = image.Pixels)
            fixed (int* x0Ptr = x0Off)
            fixed (int* x1Ptr = x1Off)
            fixed (int* wxPtr = wxArr)
            {
                if (dstH >= ParallelRowStripe * 2
                    && (long)dstW * dstH >= ParallelPixelThreshold
                    && Environment.ProcessorCount > 1)
                {
                    nint dstAddr = (nint)basePtr;
                    nint srcAddr = (nint)srcBase;
                    nint x0Addr = (nint)x0Ptr;
                    nint x1Addr = (nint)x1Ptr;
                    nint wxAddr = (nint)wxPtr;
                    int stripeCount = (dstH + ParallelRowStripe - 1) / ParallelRowStripe;

                    Parallel.For(0, stripeCount, stripe =>
                    {
                        int yStart = clippedDst.Y + (stripe * ParallelRowStripe);
                        int yEnd = Math.Min(clippedDst.Bottom, yStart + ParallelRowStripe);
                        BlitRows(
                            (uint*)dstAddr,
                            stridePixels,
                            (byte*)srcAddr,
                            imgStrideBytes,
                            (int*)x0Addr,
                            (int*)x1Addr,
                            (int*)wxAddr,
                            clippedDst.X,
                            dstW,
                            yStart,
                            yEnd,
                            dstRect.Y,
                            srcRect.Y,
                            srcRect.Height,
                            invDstH,
                            minY,
                            maxY);
                    });
                }
                else
                {
                    BlitRows(
                        basePtr,
                        stridePixels,
                        srcBase,
                        imgStrideBytes,
                        x0Ptr,
                        x1Ptr,
                        wxPtr,
                        clippedDst.X,
                        dstW,
                        clippedDst.Y,
                        clippedDst.Bottom,
                        dstRect.Y,
                        srcRect.Y,
                        srcRect.Height,
                        invDstH,
                        minY,
                        maxY);
                }
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(x0Off);
            ArrayPool<int>.Shared.Return(x1Off);
            ArrayPool<int>.Shared.Return(wxArr);
        }
    }

    /// <summary>
    ///     Precomputes source column byte offsets and 8-bit horizontal interpolation weights for each destination column.
    /// </summary>
    /// <param name="srcRect">Source rectangle.</param>
    /// <param name="dstRect">Destination rectangle.</param>
    /// <param name="validSrc">Valid clamped source bounds.</param>
    /// <param name="startX">First clipped destination X coordinate.</param>
    /// <param name="width">Number of destination columns.</param>
    /// <param name="x0Off">Output left-neighbor byte offsets.</param>
    /// <param name="x1Off">Output right-neighbor byte offsets.</param>
    /// <param name="wxArr">Output horizontal weights in <c>[0, 256]</c>.</param>
    private static void PrecomputeHorizontalMap(
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect validSrc,
        int startX,
        int width,
        int[] x0Off,
        int[] x1Off,
        int[] wxArr)
    {
        float invDstW = 1.0f / dstRect.Width;
        int minX = validSrc.X;
        int maxX = validSrc.Right - 1;

        for (int col = 0; col < width; col++)
        {
            int dx = startX + col;
            float fx = (((dx - dstRect.X) + 0.5f) * srcRect.Width * invDstW) - 0.5f + srcRect.X;
            int x0 = (int)MathF.Floor(fx);
            float tx = fx - x0;
            if (x0 < minX)
            {
                x0 = minX;
                tx = 0.0f;
            }
            else if (x0 >= maxX)
            {
                x0 = maxX;
                tx = 0.0f;
            }

            int x1 = x0 + 1;
            if (x1 > maxX)
            {
                x1 = maxX;
                tx = 0.0f;
            }

            x0Off[col] = x0 * 4;
            x1Off[col] = x1 * 4;
            wxArr[col] = (int)MathF.Round(tx * 256.0f);
        }
    }

    /// <summary>
    ///     Renders a contiguous vertical stripe of bilinear-filtered rows into the framebuffer.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="srcBase">Source image byte pointer.</param>
    /// <param name="srcStrideBytes">Source row stride in bytes.</param>
    /// <param name="x0Off">Precomputed left-neighbor byte offsets.</param>
    /// <param name="x1Off">Precomputed right-neighbor byte offsets.</param>
    /// <param name="wxArr">Precomputed horizontal weights in <c>[0, 256]</c>.</param>
    /// <param name="dstStartX">First destination X pixel.</param>
    /// <param name="width">Number of columns to render.</param>
    /// <param name="yStart">First destination Y row (inclusive).</param>
    /// <param name="yEnd">Last destination Y row (exclusive).</param>
    /// <param name="dstRectY">Unclipped destination top edge.</param>
    /// <param name="srcRectY">Source top edge.</param>
    /// <param name="srcRectH">Source height.</param>
    /// <param name="invDstH">Reciprocal of destination height.</param>
    /// <param name="minY">Minimum valid source Y coordinate.</param>
    /// <param name="maxY">Maximum valid source Y coordinate.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void BlitRows(
        uint* basePtr,
        int stridePixels,
        byte* srcBase,
        int srcStrideBytes,
        int* x0Off,
        int* x1Off,
        int* wxArr,
        int dstStartX,
        int width,
        int yStart,
        int yEnd,
        int dstRectY,
        int srcRectY,
        int srcRectH,
        float invDstH,
        int minY,
        int maxY)
    {
        for (int dy = yStart; dy < yEnd; dy++)
        {
            float fy = (((dy - dstRectY) + 0.5f) * srcRectH * invDstH) - 0.5f + srcRectY;
            int y0 = (int)MathF.Floor(fy);
            float ty = fy - y0;
            if (y0 < minY)
            {
                y0 = minY;
                ty = 0.0f;
            }
            else if (y0 >= maxY)
            {
                y0 = maxY;
                ty = 0.0f;
            }

            int y1 = y0 + 1;
            if (y1 > maxY)
            {
                y1 = maxY;
                ty = 0.0f;
            }

            int wy = (int)MathF.Round(ty * 256.0f);
            int invWy = 256 - wy;
            byte* row0 = srcBase + (y0 * srcStrideBytes);
            byte* row1 = srcBase + (y1 * srcStrideBytes);
            uint* dstRow = basePtr + (dy * stridePixels) + dstStartX;

            for (int col = 0; col < width; col++)
            {
                int o0 = x0Off[col];
                int o1 = x1Off[col];
                uint p00 = *(uint*)(row0 + o0);
                uint p10 = *(uint*)(row0 + o1);
                uint p01 = *(uint*)(row1 + o0);
                uint p11 = *(uint*)(row1 + o1);

                if (((p00 | p10 | p01 | p11) & 0xFF000000u) == 0u)
                {
                    continue;
                }

                if (p00 == p10 && p00 == p01 && p00 == p11)
                {
                    uint alpha = p00 >> 24;
                    if (alpha == 255u)
                    {
                        dstRow[col] = ((p00 & 0x00FF0000u) >> 16)
                            | (p00 & 0x0000FF00u)
                            | ((p00 & 0x000000FFu) << 16)
                            | 0xFF000000u;
                    }
                    else
                    {
                        PixelMath.BlendPixel(
                            dstRow + col,
                            (int)(p00 & 0xFFu),
                            (int)((p00 >> 8) & 0xFFu),
                            (int)((p00 >> 16) & 0xFFu),
                            (int)alpha);
                    }

                    continue;
                }

                int wx = wxArr[col];
                int invWx = 256 - wx;
                int w00 = invWx * invWy;
                int w10 = wx * invWy;
                int w01 = invWx * wy;
                int w11 = wx * wy;

                int sr = (((int)(p00 & 0xFFu) * w00) + ((int)(p10 & 0xFFu) * w10) + ((int)(p01 & 0xFFu) * w01) + ((int)(p11 & 0xFFu) * w11) + 32768) >> 16;
                int sg = (((int)((p00 >> 8) & 0xFFu) * w00) + ((int)((p10 >> 8) & 0xFFu) * w10) + ((int)((p01 >> 8) & 0xFFu) * w01) + ((int)((p11 >> 8) & 0xFFu) * w11) + 32768) >> 16;
                int sb = (((int)((p00 >> 16) & 0xFFu) * w00) + ((int)((p10 >> 16) & 0xFFu) * w10) + ((int)((p01 >> 16) & 0xFFu) * w01) + ((int)((p11 >> 16) & 0xFFu) * w11) + 32768) >> 16;

                if (((p00 & p10 & p01 & p11) & 0xFF000000u) == 0xFF000000u)
                {
                    dstRow[col] = (uint)sb | ((uint)sg << 8) | ((uint)sr << 16) | 0xFF000000u;
                }
                else
                {
                    int sa = (((int)(p00 >> 24) * w00) + ((int)(p10 >> 24) * w10) + ((int)(p01 >> 24) * w01) + ((int)(p11 >> 24) * w11) + 32768) >> 16;
                    PixelMath.BlendPixel(dstRow + col, sr, sg, sb, sa);
                }
            }
        }
    }
}
