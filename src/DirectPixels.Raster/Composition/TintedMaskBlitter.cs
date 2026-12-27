using DirectPixels.Abstractions.Pixels;
using DirectPixels.Raster.Images;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Blits tinted RGBA8888 alpha masks and glyph atlases onto an opaque BGRA8888 framebuffer with fast 1:1 and scaled or mirrored paths.
/// </summary>
internal sealed unsafe class TintedMaskBlitter
{
    /// <summary>
    ///     Renders a tinted RGBA8888 mask sub-rectangle into <paramref name="clippedDst"/>.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="image">Source RGBA8888 image.</param>
    /// <param name="srcRect">Source sub-rectangle in image coordinates.</param>
    /// <param name="dstRect">Unclipped destination rectangle.</param>
    /// <param name="clippedDst">Destination rectangle clipped against framebuffer and scissor bounds.</param>
    /// <param name="tint">Color and alpha multiplier.</param>
    /// <param name="flipX">Mirrors horizontally when <see langword="true"/>.</param>
    /// <param name="flipY">Mirrors vertically when <see langword="true"/>.</param>
    public void Blit(
        uint* basePtr,
        int stridePixels,
        CpuRgbaImage image,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst,
        PixelColor tint,
        bool flipX,
        bool flipY)
    {
        PixelRect validSrc = srcRect.Intersect(new PixelRect(0, 0, image.Width, image.Height));
        if (validSrc.IsEmpty)
        {
            return;
        }

        if (!flipX && !flipY && srcRect.Width == dstRect.Width && srcRect.Height == dstRect.Height)
        {
            if (!PixelMath.TryGetOneToOneMapping(validSrc, srcRect, dstRect, clippedDst, out int srcX, out int srcY, out int dstX, out int dstY, out int width, out int height))
            {
                return;
            }

            fixed (byte* srcBase = image.Pixels)
            {
                for (int row = 0; row < height; row++)
                {
                    uint* dstRow = basePtr + (((dstY + row) * stridePixels) + dstX);
                    byte* srcRow = srcBase + ((((srcY + row) * image.Width) + srcX) * 4);
                    PixelRowBlitter.BlendTintedRow1To1(dstRow, srcRow, width, tint.Red, tint.Green, tint.Blue, tint.Alpha);
                }
            }

            return;
        }

        BlitScaledOrFlipped(basePtr, stridePixels, image, validSrc, srcRect, dstRect, clippedDst, tint, flipX, flipY);
    }

    /// <summary>
    ///     Handles scaled or mirrored mask blits with nearest-neighbor sampling and exact alpha blending.
    /// </summary>
    /// <param name="basePtr">Framebuffer base pixel pointer.</param>
    /// <param name="stridePixels">Framebuffer row stride in pixels.</param>
    /// <param name="image">Source RGBA8888 image.</param>
    /// <param name="validSrc">Clamped valid source bounds.</param>
    /// <param name="srcRect">Original source rectangle.</param>
    /// <param name="dstRect">Original destination rectangle.</param>
    /// <param name="clippedDst">Clipped destination rectangle.</param>
    /// <param name="tint">Tint color multiplier.</param>
    /// <param name="flipX">Mirrors horizontally when <see langword="true"/>.</param>
    /// <param name="flipY">Mirrors vertically when <see langword="true"/>.</param>
    private static void BlitScaledOrFlipped(
        uint* basePtr,
        int stridePixels,
        CpuRgbaImage image,
        PixelRect validSrc,
        PixelRect srcRect,
        PixelRect dstRect,
        PixelRect clippedDst,
        PixelColor tint,
        bool flipX,
        bool flipY)
    {
        for (int dy = clippedDst.Y; dy < clippedDst.Bottom; dy++)
        {
            int relY = flipY ? (dstRect.Bottom - 1 - dy) : (dy - dstRect.Y);
            int sy = srcRect.Y + (int)(((long)relY * srcRect.Height) / dstRect.Height);
            sy = Math.Clamp(sy, validSrc.Y, validSrc.Bottom - 1);
            uint* dstRow = basePtr + (dy * stridePixels);
            int srcRowBase = sy * image.Width;

            for (int dx = clippedDst.X; dx < clippedDst.Right; dx++)
            {
                int relX = flipX ? (dstRect.Right - 1 - dx) : (dx - dstRect.X);
                int sx = srcRect.X + (int)(((long)relX * srcRect.Width) / dstRect.Width);
                sx = Math.Clamp(sx, validSrc.X, validSrc.Right - 1);
                int idx = (srcRowBase + sx) * 4;
                int maskAlpha = image.Pixels[idx + 3];
                if (maskAlpha == 0)
                {
                    continue;
                }

                int effectiveAlpha = tint.Alpha == 255 ? maskAlpha : PixelMath.Mul255(maskAlpha, tint.Alpha);
                if (effectiveAlpha == 0)
                {
                    continue;
                }

                int pr = image.Pixels[idx];
                int pg = image.Pixels[idx + 1];
                int pb = image.Pixels[idx + 2];
                int effRed = pr == 255 && pg == 255 && pb == 255 ? tint.Red : PixelMath.Mul255(pr, tint.Red);
                int effGreen = pr == 255 && pg == 255 && pb == 255 ? tint.Green : PixelMath.Mul255(pg, tint.Green);
                int effBlue = pr == 255 && pg == 255 && pb == 255 ? tint.Blue : PixelMath.Mul255(pb, tint.Blue);
                PixelMath.BlendPixel(dstRow + dx, effRed, effGreen, effBlue, effectiveAlpha);
            }
        }
    }
}
