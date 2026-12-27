using DirectPixels.Raster.Abstractions;
using DirectPixels.Raster.Composition;

namespace DirectPixels.Raster;

/// <summary>
///     Creates <see cref="IRasterCanvas"/> instances backed by the cross-platform SIMD BGRA8888 compositor.
/// </summary>
public sealed class RasterCanvasFactory
{
    /// <summary>
    ///     Initializes a <see cref="RasterCanvasFactory"/> instance.
    /// </summary>
    private RasterCanvasFactory()
    {
    }

    /// <summary>
    ///     Creates a new unbound <see cref="IRasterCanvas"/> ready for a platform backend to attach a managed or unmanaged pixel buffer.
    /// </summary>
    /// <returns>A newly initialized SIMD raster canvas.</returns>
    public static IRasterCanvas Create()
        => new SimdFramebufferCanvas();
}
