using System.Runtime.CompilerServices;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Hot-path row blitters for 1:1 RGBA8888 images, tinted RGBA8888 masks, and caller-owned BGRA8888 pixel spans.
/// </summary>
internal static unsafe class PixelRowBlitter
{
    /// <summary>
    ///     Blits one row of straight-alpha RGBA8888 pixels onto an opaque BGRA8888 framebuffer row.
    /// </summary>
    /// <param name="dst">Destination BGRA8888 row pointer.</param>
    /// <param name="srcRgba">Source RGBA8888 byte pointer.</param>
    /// <param name="count">Number of pixels to process.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void BlitRgbaRow1To1(uint* dst, byte* srcRgba, int count)
    {
        if (dst == null || srcRgba == null || count <= 0)
        {
            return;
        }

        uint* src = (uint*)srcRgba;
        for (int i = 0; i < count; i++)
        {
            uint packed = src[i];
            uint alpha = packed >> 24;
            if (alpha == 0u)
            {
                continue;
            }

            if (alpha == 255u)
            {
                dst[i] = ((packed & 0x00FF0000u) >> 16)
                    | (packed & 0x0000FF00u)
                    | ((packed & 0x000000FFu) << 16)
                    | 0xFF000000u;
            }
            else
            {
                uint destPixel = dst[i];
                int sa = (int)alpha;
                int invA = 255 - sa;
                int sr = (int)(packed & 0xFFu);
                int sg = (int)((packed >> 8) & 0xFFu);
                int sb = (int)((packed >> 16) & 0xFFu);
                int ob = PixelMath.Div255((sb * sa) + ((int)(destPixel & 0xFFu) * invA));
                int og = PixelMath.Div255((sg * sa) + ((int)((destPixel >> 8) & 0xFFu) * invA));
                int orr = PixelMath.Div255((sr * sa) + ((int)((destPixel >> 16) & 0xFFu) * invA));
                dst[i] = (uint)ob | ((uint)og << 8) | ((uint)orr << 16) | 0xFF000000u;
            }
        }
    }

    /// <summary>
    ///     Blits one row of tinted RGBA8888 mask pixels onto an opaque BGRA8888 framebuffer row.
    /// </summary>
    /// <param name="dst">Destination BGRA8888 row pointer.</param>
    /// <param name="srcRgba">Source RGBA8888 mask pointer.</param>
    /// <param name="count">Number of pixels to process.</param>
    /// <param name="tintRed">Tint red multiplier (0..255).</param>
    /// <param name="tintGreen">Tint green multiplier (0..255).</param>
    /// <param name="tintBlue">Tint blue multiplier (0..255).</param>
    /// <param name="tintAlpha">Tint opacity multiplier (0..255).</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void BlendTintedRow1To1(uint* dst, byte* srcRgba, int count, byte tintRed, byte tintGreen, byte tintBlue, byte tintAlpha)
    {
        if (dst == null || srcRgba == null || count <= 0)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            uint packed = *(uint*)(srcRgba + (i * 4));
            if ((packed & 0xFF000000u) == 0u)
            {
                continue;
            }

            int maskAlpha = (int)(packed >> 24);
            int effectiveAlpha = tintAlpha == 255 ? maskAlpha : PixelMath.Mul255(maskAlpha, tintAlpha);
            if (effectiveAlpha == 0)
            {
                continue;
            }

            int effRed;
            int effGreen;
            int effBlue;
            if ((packed & 0x00FFFFFFu) == 0x00FFFFFFu)
            {
                effRed = tintRed;
                effGreen = tintGreen;
                effBlue = tintBlue;
            }
            else
            {
                effRed = PixelMath.Mul255((int)(packed & 0xFFu), tintRed);
                effGreen = PixelMath.Mul255((int)((packed >> 8) & 0xFFu), tintGreen);
                effBlue = PixelMath.Mul255((int)((packed >> 16) & 0xFFu), tintBlue);
            }

            if (effectiveAlpha == 255)
            {
                dst[i] = (uint)effBlue | ((uint)effGreen << 8) | ((uint)effRed << 16) | 0xFF000000u;
            }
            else
            {
                uint destPixel = dst[i];
                int invA = 255 - effectiveAlpha;
                int ob = PixelMath.Div255((effBlue * effectiveAlpha) + ((int)(destPixel & 0xFFu) * invA));
                int og = PixelMath.Div255((effGreen * effectiveAlpha) + ((int)((destPixel >> 8) & 0xFFu) * invA));
                int orr = PixelMath.Div255((effRed * effectiveAlpha) + ((int)((destPixel >> 16) & 0xFFu) * invA));
                dst[i] = (uint)ob | ((uint)og << 8) | ((uint)orr << 16) | 0xFF000000u;
            }
        }
    }

    /// <summary>
    ///     Copies or alpha-blends one row of packed BGRA8888 pixels onto an opaque BGRA8888 destination row.
    /// </summary>
    /// <param name="dst">Destination BGRA8888 row pointer.</param>
    /// <param name="srcBgra">Source BGRA8888 row pointer.</param>
    /// <param name="count">Number of pixels to copy or blend.</param>
    /// <param name="blendAlpha"><see langword="true"/> to straight-alpha blend; <see langword="false"/> to copy and force alpha opaque.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void BlitBgraRow(uint* dst, uint* srcBgra, int count, bool blendAlpha)
    {
        if (dst == null || srcBgra == null || count <= 0)
        {
            return;
        }

        if (!blendAlpha)
        {
            for (int i = 0; i < count; i++)
            {
                dst[i] = srcBgra[i] | 0xFF000000u;
            }

            return;
        }

        for (int i = 0; i < count; i++)
        {
            uint src = srcBgra[i];
            int sa = (int)(src >> 24);
            if (sa == 0)
            {
                continue;
            }

            if (sa == 255)
            {
                dst[i] = src;
                continue;
            }

            uint destPixel = dst[i];
            int invA = 255 - sa;
            int sb = (int)(src & 0xFFu);
            int sg = (int)((src >> 8) & 0xFFu);
            int sr = (int)((src >> 16) & 0xFFu);
            int ob = PixelMath.Div255((sb * sa) + ((int)(destPixel & 0xFFu) * invA));
            int og = PixelMath.Div255((sg * sa) + ((int)((destPixel >> 8) & 0xFFu) * invA));
            int orr = PixelMath.Div255((sr * sa) + ((int)((destPixel >> 16) & 0xFFu) * invA));
            dst[i] = (uint)ob | ((uint)og << 8) | ((uint)orr << 16) | 0xFF000000u;
        }
    }
}
