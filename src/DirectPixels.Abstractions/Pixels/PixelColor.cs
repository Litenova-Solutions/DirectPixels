namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Immutable 32-bit RGBA color with 8-bit channels in straight (non-premultiplied) alpha format.
/// </summary>
/// <param name="Red">Red channel intensity from 0 to 255.</param>
/// <param name="Green">Green channel intensity from 0 to 255.</param>
/// <param name="Blue">Blue channel intensity from 0 to 255.</param>
/// <param name="Alpha">Opacity channel from 0 (fully transparent) to 255 (fully opaque).</param>
public readonly record struct PixelColor(byte Red, byte Green, byte Blue, byte Alpha = 255)
{
    /// <summary>
    ///     Opaque black (<c>0, 0, 0, 255</c>).
    /// </summary>
    public static PixelColor Black => new(0, 0, 0, 255);

    /// <summary>
    ///     Opaque white (<c>255, 255, 255, 255</c>).
    /// </summary>
    public static PixelColor White => new(255, 255, 255, 255);

    /// <summary>
    ///     Fully transparent black (<c>0, 0, 0, 0</c>).
    /// </summary>
    public static PixelColor Transparent => new(0, 0, 0, 0);

    /// <summary>
    ///     Packs this color into a little-endian BGRA8888 32-bit integer (<c>0xAARRGGBB</c> in memory as B, G, R, A).
    /// </summary>
    /// <returns>The packed 32-bit BGRA pixel value.</returns>
    public uint ToBgra32()
        => (uint)Blue | ((uint)Green << 8) | ((uint)Red << 16) | ((uint)Alpha << 24);

    /// <summary>
    ///     Unpacks a little-endian BGRA8888 32-bit integer into a <see cref="PixelColor"/>.
    /// </summary>
    /// <param name="bgra">Packed 32-bit BGRA pixel value.</param>
    /// <returns>The unpacked color value.</returns>
    public static PixelColor FromBgra32(uint bgra)
        => new(
            (byte)((bgra >> 16) & 0xFFu),
            (byte)((bgra >> 8) & 0xFFu),
            (byte)(bgra & 0xFFu),
            (byte)((bgra >> 24) & 0xFFu));
}
