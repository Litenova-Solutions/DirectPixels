using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace DirectPixels.Raster.Composition;

/// <summary>
///     Hardware SIMD (<see cref="Vector256"/> and <see cref="Vector128"/>) solid fill and straight-alpha row blender for opaque BGRA8888 framebuffers.
/// </summary>
internal sealed unsafe class SimdSolidBlender
{
    /// <summary>
    ///     Indicates whether 256-bit SIMD instructions are hardware-accelerated on this CPU.
    /// </summary>
    private readonly bool _hasVector256 = Vector256.IsHardwareAccelerated;

    /// <summary>
    ///     Indicates whether 128-bit SIMD instructions are hardware-accelerated on this CPU.
    /// </summary>
    private readonly bool _hasVector128 = Vector128.IsHardwareAccelerated;

    /// <summary>
    ///     Fills <paramref name="count"/> contiguous BGRA8888 pixels with an opaque packed color value.
    /// </summary>
    /// <param name="dst">Destination row pointer.</param>
    /// <param name="count">Number of pixels to fill.</param>
    /// <param name="bgra">Packed opaque BGRA8888 color.</param>
    public void FillSpanOpaque(uint* dst, int count, uint bgra)
    {
        if (dst == null || count <= 0)
        {
            return;
        }

        int i = 0;
        if (_hasVector256)
        {
            Vector256<uint> wide = Vector256.Create(bgra);
            int limit = count & ~7;
            for (; i < limit; i += 8)
            {
                wide.Store(dst + i);
            }
        }

        if (_hasVector128)
        {
            Vector128<uint> narrow = Vector128.Create(bgra);
            int limit = count & ~3;
            for (; i < limit; i += 4)
            {
                narrow.Store(dst + i);
            }
        }

        for (; i < count; i++)
        {
            dst[i] = bgra;
        }
    }

    /// <summary>
    ///     Straight-alpha blends a constant RGBA color across <paramref name="count"/> contiguous BGRA8888 destination pixels.
    /// </summary>
    /// <param name="dst">Destination row pointer.</param>
    /// <param name="count">Number of pixels to blend.</param>
    /// <param name="srcRed">Source red channel (0..255).</param>
    /// <param name="srcGreen">Source green channel (0..255).</param>
    /// <param name="srcBlue">Source blue channel (0..255).</param>
    /// <param name="srcAlpha">Source alpha opacity (0..255).</param>
    public void BlendSpanSolid(uint* dst, int count, byte srcRed, byte srcGreen, byte srcBlue, byte srcAlpha)
    {
        if (dst == null || count <= 0 || srcAlpha == 0)
        {
            return;
        }

        if (srcAlpha == 255)
        {
            uint bgra = (uint)srcBlue | ((uint)srcGreen << 8) | ((uint)srcRed << 16) | 0xFF000000u;
            FillSpanOpaque(dst, count, bgra);
            return;
        }

        int invAlpha = 255 - srcAlpha;
        int offset = 0;
        if (_hasVector256 && count >= 8)
        {
            offset = BlendSpanSolidSimd256(dst, count, srcRed, srcGreen, srcBlue, srcAlpha, invAlpha);
        }

        if (_hasVector128 && (count - offset) >= 4)
        {
            offset += BlendSpanSolidSimd128(dst + offset, count - offset, srcRed, srcGreen, srcBlue, srcAlpha, invAlpha);
        }

        for (int i = offset; i < count; i++)
        {
            uint pixel = dst[i];
            int outBlue = PixelMath.Div255(((int)(pixel & 0xFFu) * invAlpha) + (srcBlue * srcAlpha));
            int outGreen = PixelMath.Div255(((int)((pixel >> 8) & 0xFFu) * invAlpha) + (srcGreen * srcAlpha));
            int outRed = PixelMath.Div255(((int)((pixel >> 16) & 0xFFu) * invAlpha) + (srcRed * srcAlpha));
            dst[i] = (uint)outBlue | ((uint)outGreen << 8) | ((uint)outRed << 16) | 0xFF000000u;
        }
    }

    /// <summary>
    ///     Processes 8 pixels per iteration using 256-bit SIMD lanes.
    /// </summary>
    /// <param name="dst">Destination pixel pointer.</param>
    /// <param name="count">Total available pixels.</param>
    /// <param name="srcRed">Source red channel.</param>
    /// <param name="srcGreen">Source green channel.</param>
    /// <param name="srcBlue">Source blue channel.</param>
    /// <param name="srcAlpha">Source alpha channel.</param>
    /// <param name="invAlpha">Complement alpha (<c>255 - srcAlpha</c>).</param>
    /// <returns>Number of pixels blended.</returns>
    private static int BlendSpanSolidSimd256(uint* dst, int count, byte srcRed, byte srcGreen, byte srcBlue, byte srcAlpha, int invAlpha)
    {
        ushort* srcPtr = stackalloc ushort[16];
        ushort* maskPtr = stackalloc ushort[16];
        for (int p = 0; p < 4; p++)
        {
            int o = p * 4;
            srcPtr[o] = srcBlue;
            srcPtr[o + 1] = srcGreen;
            srcPtr[o + 2] = srcRed;
            srcPtr[o + 3] = 255;
            maskPtr[o] = 0;
            maskPtr[o + 1] = 0;
            maskPtr[o + 2] = 0;
            maskPtr[o + 3] = 0xFFFF;
        }

        Vector256<ushort> srcVec = Vector256.Load(srcPtr);
        Vector256<ushort> alphaMask = Vector256.Load(maskPtr);
        Vector256<ushort> saVec = Vector256.Create((ushort)srcAlpha);
        Vector256<ushort> invVec = Vector256.Create((ushort)invAlpha);
        Vector256<ushort> oneVec = Vector256.Create((ushort)1);
        Vector256<ushort> opaqueVec = Vector256.Create((ushort)255);

        int vecLimit = count & ~7;
        int i = 0;
        for (; i < vecLimit; i += 8)
        {
            Vector256<byte> bytes = Vector256.Load((byte*)(dst + i));
            Vector256<ushort> lo = Vector256.WidenLower(bytes);
            Vector256<ushort> hi = Vector256.WidenUpper(bytes);
            Vector256<ushort> rLo = BlendSixteenChannels(lo, srcVec, saVec, invVec, oneVec, alphaMask, opaqueVec);
            Vector256<ushort> rHi = BlendSixteenChannels(hi, srcVec, saVec, invVec, oneVec, alphaMask, opaqueVec);
            Vector256<byte> packed = Vector256.Narrow(rLo, rHi);
            packed.Store((byte*)(dst + i));
        }

        return i;
    }

    /// <summary>
    ///     Blends 16 widened 16-bit color channels in parallel and forces destination alpha to 255.
    /// </summary>
    /// <param name="dstVec">Widened destination channels.</param>
    /// <param name="srcVec">Widened source channels.</param>
    /// <param name="saVec">Broadcast source alpha.</param>
    /// <param name="invVec">Broadcast inverse alpha.</param>
    /// <param name="oneVec">Broadcast constant 1 for exact division by 255.</param>
    /// <param name="alphaMask">Lane mask identifying alpha channels.</param>
    /// <param name="opaqueVec">Broadcast constant 255.</param>
    /// <returns>Blended 16-bit channel vector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector256<ushort> BlendSixteenChannels(
        Vector256<ushort> dstVec,
        Vector256<ushort> srcVec,
        Vector256<ushort> saVec,
        Vector256<ushort> invVec,
        Vector256<ushort> oneVec,
        Vector256<ushort> alphaMask,
        Vector256<ushort> opaqueVec)
    {
        Vector256<ushort> t = Vector256.Add(
            Vector256.Multiply(srcVec, saVec),
            Vector256.Multiply(dstVec, invVec));
        Vector256<ushort> sum = Vector256.ShiftRightLogical(
            Vector256.Add(Vector256.Add(t, oneVec), Vector256.ShiftRightLogical(t, 8)), 8);
        return Vector256.ConditionalSelect(alphaMask, opaqueVec, sum);
    }

    /// <summary>
    ///     Processes 4 pixels per iteration using 128-bit SIMD lanes.
    /// </summary>
    /// <param name="dst">Destination pixel pointer.</param>
    /// <param name="count">Total available pixels.</param>
    /// <param name="srcRed">Source red channel.</param>
    /// <param name="srcGreen">Source green channel.</param>
    /// <param name="srcBlue">Source blue channel.</param>
    /// <param name="srcAlpha">Source alpha channel.</param>
    /// <param name="invAlpha">Complement alpha (<c>255 - srcAlpha</c>).</param>
    /// <returns>Number of pixels blended.</returns>
    private static int BlendSpanSolidSimd128(uint* dst, int count, byte srcRed, byte srcGreen, byte srcBlue, byte srcAlpha, int invAlpha)
    {
        ushort* srcPtr = stackalloc ushort[8];
        ushort* maskPtr = stackalloc ushort[8];
        for (int p = 0; p < 2; p++)
        {
            int o = p * 4;
            srcPtr[o] = srcBlue;
            srcPtr[o + 1] = srcGreen;
            srcPtr[o + 2] = srcRed;
            srcPtr[o + 3] = 255;
            maskPtr[o] = 0;
            maskPtr[o + 1] = 0;
            maskPtr[o + 2] = 0;
            maskPtr[o + 3] = 0xFFFF;
        }

        Vector128<ushort> srcVec = Vector128.Load(srcPtr);
        Vector128<ushort> alphaMask = Vector128.Load(maskPtr);
        Vector128<ushort> saVec = Vector128.Create((ushort)srcAlpha);
        Vector128<ushort> invVec = Vector128.Create((ushort)invAlpha);
        Vector128<ushort> oneVec = Vector128.Create((ushort)1);
        Vector128<ushort> opaqueVec = Vector128.Create((ushort)255);

        int vecLimit = count & ~3;
        int i = 0;
        for (; i < vecLimit; i += 4)
        {
            Vector128<byte> bytes = Vector128.Load((byte*)(dst + i));
            Vector128<ushort> lo = Vector128.WidenLower(bytes);
            Vector128<ushort> hi = Vector128.WidenUpper(bytes);
            Vector128<ushort> rLo = BlendEightChannels(lo, srcVec, saVec, invVec, oneVec, alphaMask, opaqueVec);
            Vector128<ushort> rHi = BlendEightChannels(hi, srcVec, saVec, invVec, oneVec, alphaMask, opaqueVec);
            Vector128<byte> packed = Vector128.Narrow(rLo, rHi);
            packed.Store((byte*)(dst + i));
        }

        return i;
    }

    /// <summary>
    ///     Blends 8 widened 16-bit color channels in parallel and forces destination alpha to 255.
    /// </summary>
    /// <param name="dstVec">Widened destination channels.</param>
    /// <param name="srcVec">Widened source channels.</param>
    /// <param name="saVec">Broadcast source alpha.</param>
    /// <param name="invVec">Broadcast inverse alpha.</param>
    /// <param name="oneVec">Broadcast constant 1 for exact division by 255.</param>
    /// <param name="alphaMask">Lane mask identifying alpha channels.</param>
    /// <param name="opaqueVec">Broadcast constant 255.</param>
    /// <returns>Blended 16-bit channel vector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<ushort> BlendEightChannels(
        Vector128<ushort> dstVec,
        Vector128<ushort> srcVec,
        Vector128<ushort> saVec,
        Vector128<ushort> invVec,
        Vector128<ushort> oneVec,
        Vector128<ushort> alphaMask,
        Vector128<ushort> opaqueVec)
    {
        Vector128<ushort> t = Vector128.Add(
            Vector128.Multiply(srcVec, saVec),
            Vector128.Multiply(dstVec, invVec));
        Vector128<ushort> sum = Vector128.ShiftRightLogical(
            Vector128.Add(Vector128.Add(t, oneVec), Vector128.ShiftRightLogical(t, 8)), 8);
        return Vector128.ConditionalSelect(alphaMask, opaqueVec, sum);
    }
}
