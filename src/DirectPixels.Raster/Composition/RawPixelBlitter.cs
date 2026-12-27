using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Blits caller-owned packed BGRA8888 pixel spans directly onto the framebuffer with scissor clipping.
/// </summary>
internal sealed unsafe class RawPixelBlitter
{
    /// <summary>
    ///     Copies or straight-alpha blends <paramref name="bgraPixels"/> into <paramref name="clippedDst"/>.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="bgraPixels">Caller-owned BGRA8888 source span.</param>
    /// <param name="srcStridePixels">Row pitch in pixels of <paramref name="bgraPixels"/>.</param>
    /// <param name="dstRect">Unclipped destination rectangle.</param>
    /// <param name="clippedDst">Destination rectangle clipped against framebuffer and scissor bounds.</param>
    /// <param name="blendAlpha">Whether to alpha-blend source pixels.</param>
    public void Blit(
        uint* basePtr,
        int stridePixels,
        ReadOnlySpan<uint> bgraPixels,
        int srcStridePixels,
        PixelRect dstRect,
        PixelRect clippedDst,
        bool blendAlpha)
    {
        if (srcStridePixels < dstRect.Width || clippedDst.IsEmpty)
        {
            return;
        }

        int srcStartX = clippedDst.X - dstRect.X;
        int srcStartY = clippedDst.Y - dstRect.Y;
        int copyWidth = clippedDst.Width;

        fixed (uint* srcBase = bgraPixels)
        {
            for (int row = 0; row < clippedDst.Height; row++)
            {
                long srcOffset = ((long)(srcStartY + row) * srcStridePixels) + srcStartX;
                if (srcOffset < 0 || srcOffset + copyWidth > bgraPixels.Length)
                {
                    return;
                }

                uint* dstRow = basePtr + (((clippedDst.Y + row) * stridePixels) + clippedDst.X);
                PixelRowBlitter.BlitBgraRow(dstRow, srcBase + srcOffset, copyWidth, blendAlpha);
            }
        }
    }
}
