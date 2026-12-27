using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Owns a POSIX <c>memfd_create</c> and <c>mmap</c> shared-memory mapping backing one <c>wl_shm</c> buffer slot.
/// </summary>
internal sealed unsafe class ShmMemoryMapping : IDisposable
{
    /// <summary>Mapped base address in process virtual memory.</summary>
    private nint _address;

    /// <summary>Length of the mapping in bytes.</summary>
    private int _byteSize;

    /// <summary>Backing memfd file descriptor until closed after <c>wl_shm_pool</c> creation.</summary>
    private int _fd;

    /// <summary>Initializes an active shared memory mapping.</summary>
    /// <param name="address">Mapped base address.</param>
    /// <param name="byteSize">Mapping byte size.</param>
    /// <param name="fd">Backing memfd descriptor.</param>
    private ShmMemoryMapping(nint address, int byteSize, int fd)
    {
        _address = address;
        _byteSize = byteSize;
        _fd = fd;
    }

    /// <summary>Pointer to the mapped BGRA8888 pixel storage, or zero when unmapped.</summary>
    public nint Pixels => _address;

    /// <summary>Open memfd file descriptor, or <c>-1</c> after <see cref="CloseFileDescriptor"/>.</summary>
    public int FileDescriptor => _fd;

    /// <summary>Creates and maps a new shared-memory buffer of <paramref name="byteSize"/> bytes.</summary>
    /// <param name="byteSize">Required buffer size in bytes.</param>
    /// <returns>A live mapping, or <see langword="null"/> if allocation failed.</returns>
    public static ShmMemoryMapping? TryCreate(int byteSize)
    {
        if (byteSize <= 0)
        {
            return null;
        }

        int fd = LibcBindings.MemfdCreate("directpixels-wayland-shm", LibcBindings.MfdCloexec);
        if (fd < 0)
        {
            return null;
        }

        if (LibcBindings.Ftruncate(fd, byteSize) != 0)
        {
            _ = LibcBindings.Close(fd);
            return null;
        }

        nint mapping = LibcBindings.Mmap(
            0,
            (nuint)byteSize,
            LibcBindings.ProtRead | LibcBindings.ProtWrite,
            LibcBindings.MapShared,
            fd,
            0);
        if (mapping == 0 || mapping == LibcBindings.MapFailed)
        {
            _ = LibcBindings.Close(fd);
            return null;
        }

        return new ShmMemoryMapping(mapping, byteSize, fd);
    }

    /// <summary>Closes the underlying memfd descriptor while keeping the memory mapping live.</summary>
    public void CloseFileDescriptor()
    {
        if (_fd >= 0)
        {
            _ = LibcBindings.Close(_fd);
            _fd = -1;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CloseFileDescriptor();
        if (_address != 0)
        {
            _ = LibcBindings.Munmap(_address, (nuint)_byteSize);
            _address = 0;
            _byteSize = 0;
        }
    }
}
