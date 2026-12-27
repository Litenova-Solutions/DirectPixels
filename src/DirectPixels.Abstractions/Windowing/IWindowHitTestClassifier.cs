using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Maps pointer coordinates inside a borderless window to a native compositor move or resize region.
/// </summary>
public interface IWindowHitTestClassifier
{
    /// <summary>
    ///     Determines the hit region at <paramref name="logicalPoint"/> within a window of <paramref name="logicalSize"/>.
    /// </summary>
    /// <param name="logicalPoint">Pointer position in logical compositor points relative to the window top-left corner.</param>
    /// <param name="logicalSize">Current window size in logical compositor points.</param>
    /// <returns>The classified <see cref="WindowHitRegion"/>.</returns>
    WindowHitRegion Classify(PixelPoint logicalPoint, PixelSize logicalSize);
}
