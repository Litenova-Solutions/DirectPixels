namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Convenience extensions for ergonomic scoped clipping and rectangle drawing on <see cref="IPixelCanvas"/>.
/// </summary>
public static class PixelCanvasExtensions
{
    /// <summary>
    ///     Pushes an intersected clip rectangle onto <paramref name="canvas"/> and returns a zero-allocation scope that restores the prior clip on disposal.
    /// </summary>
    /// <param name="canvas">Target pixel canvas.</param>
    /// <param name="clipRect">Clip rectangle in physical pixels.</param>
    /// <returns>Disposable scope that restores the previous clip rectangle.</returns>
    public static PixelClipScope PushClip(this IPixelCanvas canvas, PixelRect clipRect)
        => new(canvas, clipRect);

    /// <summary>
    ///     Fills <paramref name="rect"/> with <paramref name="color"/> using straight-alpha blending.
    /// </summary>
    /// <param name="canvas">Target pixel canvas.</param>
    /// <param name="rect">Destination rectangle in physical pixels.</param>
    /// <param name="color">Fill color and alpha opacity.</param>
    public static void FillRect(this IPixelCanvas canvas, PixelRect rect, PixelColor color)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        canvas.FillRect(rect.X, rect.Y, rect.Width, rect.Height, color);
    }
}
