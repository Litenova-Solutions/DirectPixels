namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Zero-allocation RAII scope that restores the previous <see cref="IPixelCanvas.ClipRect"/> when disposed.
/// </summary>
public readonly ref struct PixelClipScope
{
    /// <summary>
    ///     Target canvas whose clip state is restored on disposal.
    /// </summary>
    private readonly IPixelCanvas _canvas;

    /// <summary>
    ///     Clip rectangle that was active before this scope was entered.
    /// </summary>
    private readonly PixelRect? _previousClip;

    /// <summary>
    ///     Initializes a clip scope, applying the intersection of <paramref name="clipRect"/> with any active clip.
    /// </summary>
    /// <param name="canvas">Canvas to clip.</param>
    /// <param name="clipRect">New clip bounds in physical pixels.</param>
    public PixelClipScope(IPixelCanvas canvas, PixelRect clipRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        _canvas = canvas;
        _previousClip = canvas.ClipRect;
        PixelRect effective = _previousClip is { } current ? current.Intersect(clipRect) : clipRect;
        canvas.SetClip(effective);
    }

    /// <summary>
    ///     Restores the clip rectangle that was active before this scope began.
    /// </summary>
    public void Dispose()
        => _canvas.SetClip(_previousClip);
}
