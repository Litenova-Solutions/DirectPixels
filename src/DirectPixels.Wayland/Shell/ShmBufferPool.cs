using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Shell;

/// <summary>
///     Multi-buffered <c>wl_shm</c> backbuffer ring (2 initial slots, growing up to 4 on demand) tracking compositor <c>wl_buffer.release</c> events.
/// </summary>
internal sealed unsafe class ShmBufferPool : IDisposable
{
    /// <summary>Number of backbuffers allocated initially.</summary>
    private const int InitialSlotCount = 2;

    /// <summary>Maximum ring slots allocated when the compositor holds buffers across frames.</summary>
    private const int MaxSlotCount = 4;

    /// <summary>Bound <c>wl_shm</c> proxy.</summary>
    private readonly nint _wlShm;

    /// <summary>Allocated <c>wl_buffer</c> proxies per slot.</summary>
    private readonly nint[] _buffers = new nint[MaxSlotCount];

    /// <summary>Shared-memory mappings per slot.</summary>
    private readonly ShmMemoryMapping?[] _mappings = new ShmMemoryMapping?[MaxSlotCount];

    /// <summary>Tracks which slots are currently owned by the compositor.</summary>
    private readonly bool[] _busy = new bool[MaxSlotCount];

    /// <summary>Pinned handle passed as user data to <c>wl_buffer</c> release dispatchers.</summary>
    private readonly GCHandle _selfHandle;

    /// <summary>Number of currently allocated slots.</summary>
    private int _allocatedSlots;

    /// <summary>Index of the most recently acquired slot.</summary>
    private int _currentIndex = -1;

    /// <summary>Indicates whether the pool has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes an empty <c>wl_shm</c> buffer pool.</summary>
    /// <param name="wlShm">Bound <c>wl_shm</c> proxy.</param>
    public ShmBufferPool(nint wlShm)
    {
        _wlShm = wlShm;
        _selfHandle = GCHandle.Alloc(this);
    }

    /// <summary>Current buffer width in physical pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Current buffer height in physical pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Current row stride in pixels.</summary>
    public int StridePixels { get; private set; }

    /// <summary>Ensures ring buffers are allocated for <paramref name="width"/> by <paramref name="height"/> physical pixels.</summary>
    /// <param name="width">Target width in physical pixels.</param>
    /// <param name="height">Target height in physical pixels.</param>
    public void EnsureSize(int width, int height)
    {
        if (_disposed || width <= 0 || height <= 0)
        {
            return;
        }

        if (Width == width && Height == height && _allocatedSlots >= InitialSlotCount && _buffers[0] != 0)
        {
            return;
        }

        long byteSizeLong = (long)width * height * 4;
        if (byteSizeLong <= 0 || byteSizeLong > int.MaxValue)
        {
            return;
        }

        int byteSize = (int)byteSizeLong;
        int strideBytes = width * 4;

        for (int i = 0; i < MaxSlotCount; i++)
        {
            DestroySlot(i);
        }

        Width = width;
        Height = height;
        StridePixels = width;
        _allocatedSlots = 0;
        _currentIndex = -1;

        for (int i = 0; i < InitialSlotCount; i++)
        {
            AllocateSlot(i, width, height, strideBytes, byteSize);
            if (_buffers[i] != 0)
            {
                _allocatedSlots = i + 1;
            }
        }
    }

    /// <summary>Acquires a free backbuffer slot, expanding the ring up to <see cref="MaxSlotCount"/> if all existing slots are busy.</summary>
    /// <param name="wlBuffer">Acquired <c>wl_buffer</c> proxy.</param>
    /// <param name="pixels">Pointer to the slot's BGRA8888 pixel storage.</param>
    /// <param name="stridePixels">Row stride in pixels.</param>
    /// <returns><see langword="true"/> if a free slot was acquired; otherwise <see langword="false"/>.</returns>
    public bool TryAcquireFreeBackBuffer(out nint wlBuffer, out nint pixels, out int stridePixels)
    {
        wlBuffer = 0;
        pixels = 0;
        stridePixels = StridePixels;

        if (_disposed || Width <= 0 || Height <= 0 || _allocatedSlots <= 0)
        {
            return false;
        }

        int chosen = -1;
        for (int offset = 0; offset < _allocatedSlots; offset++)
        {
            int candidate = (_currentIndex + 1 + offset) % _allocatedSlots;
            if (_buffers[candidate] != 0 && !_busy[candidate])
            {
                chosen = candidate;
                break;
            }
        }

        if (chosen < 0 && _allocatedSlots < MaxSlotCount)
        {
            int newSlot = _allocatedSlots;
            long byteSizeLong = (long)Width * Height * 4;
            if (byteSizeLong > 0 && byteSizeLong <= int.MaxValue)
            {
                AllocateSlot(newSlot, Width, Height, Width * 4, (int)byteSizeLong);
                if (_buffers[newSlot] != 0)
                {
                    _allocatedSlots = newSlot + 1;
                    chosen = newSlot;
                }
            }
        }

        if (chosen < 0)
        {
            return false;
        }

        _currentIndex = chosen;
        wlBuffer = _buffers[chosen];
        pixels = _mappings[chosen]?.Pixels ?? 0;
        stridePixels = StridePixels;
        return wlBuffer != 0 && pixels != 0;
    }

    /// <summary>Marks the currently acquired slot as busy until the compositor sends <c>wl_buffer.release</c>.</summary>
    public void MarkCurrentBusy()
    {
        if (!_disposed && _currentIndex >= 0 && _currentIndex < MaxSlotCount)
        {
            _busy[_currentIndex] = true;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        for (int i = 0; i < MaxSlotCount; i++)
        {
            DestroySlot(i);
        }

        Width = 0;
        Height = 0;
        StridePixels = 0;
        _allocatedSlots = 0;
        _currentIndex = -1;

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Allocates a single memfd mapping and creates its <c>wl_buffer</c> proxy.</summary>
    /// <param name="slotIndex">Ring slot index.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="strideBytes">Row stride in bytes.</param>
    /// <param name="byteSize">Total buffer size in bytes.</param>
    private void AllocateSlot(int slotIndex, int width, int height, int strideBytes, int byteSize)
    {
        if (_wlShm == 0)
        {
            return;
        }

        ShmMemoryMapping? mapping = ShmMemoryMapping.TryCreate(byteSize);
        if (mapping is null)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> poolArgs = stackalloc WaylandBindings.WlArgument[3];
        poolArgs[0].O = 0;
        poolArgs[1].H = mapping.FileDescriptor;
        poolArgs[2].I = byteSize;
        nint pool = WaylandBindings.MarshalArgs(
            _wlShm,
            0u,
            WaylandProtocolTables.Instance.WlShmPool,
            WaylandBindings.ProxyGetVersion(_wlShm),
            0u,
            poolArgs);
        if (pool == 0)
        {
            mapping.Dispose();
            return;
        }

        Span<WaylandBindings.WlArgument> bufferArgs = stackalloc WaylandBindings.WlArgument[6];
        bufferArgs[0].O = 0;
        bufferArgs[1].I = 0;
        bufferArgs[2].I = width;
        bufferArgs[3].I = height;
        bufferArgs[4].I = strideBytes;
        bufferArgs[5].U = WaylandProtocolTables.ShmFormatXrgb8888;
        nint buffer = WaylandBindings.MarshalArgs(
            pool,
            0u,
            WaylandProtocolTables.Instance.WlBuffer,
            WaylandBindings.ProxyGetVersion(pool),
            0u,
            bufferArgs);

        WaylandBindings.MarshalVoid(pool, 1u, WaylandBindings.MarshalFlagDestroy);
        mapping.CloseFileDescriptor();

        if (buffer == 0)
        {
            mapping.Dispose();
            return;
        }

        _ = WaylandBindings.ProxyAddDispatcher(
            buffer,
            &BufferReleaseDispatcher,
            (void*)(nint)slotIndex,
            (void*)GCHandle.ToIntPtr(_selfHandle));

        _buffers[slotIndex] = buffer;
        _mappings[slotIndex] = mapping;
        _busy[slotIndex] = false;
    }

    /// <summary>Destroys the <c>wl_buffer</c> and unmaps shared memory for <paramref name="slotIndex"/>.</summary>
    /// <param name="slotIndex">Ring slot index.</param>
    private void DestroySlot(int slotIndex)
    {
        if (_buffers[slotIndex] != 0)
        {
            WaylandBindings.MarshalVoid(_buffers[slotIndex], 0u, WaylandBindings.MarshalFlagDestroy);
            _buffers[slotIndex] = 0;
        }

        _mappings[slotIndex]?.Dispose();
        _mappings[slotIndex] = null;
        _busy[slotIndex] = false;
    }

    /// <summary>Unmanaged Wayland callback marking a slot reusable upon <c>wl_buffer.release</c>.</summary>
    /// <param name="implementation">Encoded slot index.</param>
    /// <param name="target">Released <c>wl_buffer</c> proxy.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = release).</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire arguments.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int BufferReleaseDispatcher(
        void* implementation,
        void* target,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (opcode != 0u || target == null)
        {
            return 0;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)target);
        if (userData == 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated || handle.Target is not ShmBufferPool self || self._disposed)
        {
            return 0;
        }

        int slotIndex = (int)(nint)implementation;
        if (slotIndex >= 0 && slotIndex < self._busy.Length && self._buffers[slotIndex] == (nint)target)
        {
            self._busy[slotIndex] = false;
        }

        return 0;
    }
}
