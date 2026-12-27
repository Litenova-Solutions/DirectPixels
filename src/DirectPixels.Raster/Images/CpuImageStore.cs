using DirectPixels.Abstractions.Pixels;

namespace DirectPixels.Raster.Images;

/// <summary>
///     Slot-indexed table owning all live <see cref="CpuRgbaImage"/> buffers for a single raster canvas.
/// </summary>
internal sealed class CpuImageStore : IPixelImageStore
{
    /// <summary>
    ///     Dense slot table holding live images or <see langword="null"/> for released slots.
    /// </summary>
    private readonly List<CpuRgbaImage?> _slots = [];

    /// <summary>
    ///     Reusable free slot indices reclaimed by <see cref="Destroy"/>.
    /// </summary>
    private readonly Stack<int> _freeSlots = new();

    /// <inheritdoc />
    public PixelImageId Create(int width, int height)
    {
        CpuRgbaImage image = new(width, height);
        int slot;
        if (_freeSlots.Count > 0)
        {
            slot = _freeSlots.Pop();
        }
        else
        {
            slot = _slots.Count;
            _slots.Add(null);
        }

        _slots[slot] = image;
        return new PixelImageId(slot + 1);
    }

    /// <inheritdoc />
    public void Update(PixelImageId image, PixelRect rect, ReadOnlySpan<byte> rgbaPixels, int strideBytes)
    {
        if (TryGet(image, out CpuRgbaImage? target) && target is not null)
        {
            target.UpdateSubRect(rect, rgbaPixels, strideBytes);
        }
    }

    /// <inheritdoc />
    public void Destroy(PixelImageId image)
    {
        if (!image.IsValid)
        {
            return;
        }

        int slot = image.Value - 1;
        if (slot < 0 || slot >= _slots.Count || _slots[slot] is null)
        {
            return;
        }

        _slots[slot] = null;
        _freeSlots.Push(slot);
    }

    /// <summary>
    ///     Looks up a live <see cref="CpuRgbaImage"/> by its typed <paramref name="handle"/>.
    /// </summary>
    /// <param name="handle">Image identifier to resolve.</param>
    /// <param name="image">Resolved image when found; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the handle maps to a live image; otherwise <see langword="false"/>.</returns>
    public bool TryGet(PixelImageId handle, out CpuRgbaImage? image)
    {
        image = null;
        if (!handle.IsValid)
        {
            return false;
        }

        int slot = handle.Value - 1;
        if (slot < 0 || slot >= _slots.Count)
        {
            return false;
        }

        image = _slots[slot];
        return image is not null;
    }

    /// <summary>
    ///     Releases all allocated images and resets the slot table.
    /// </summary>
    public void Clear()
    {
        _slots.Clear();
        _freeSlots.Clear();
    }
}
