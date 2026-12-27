using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using DirectPixels.Abstractions.Input;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.DataTransfer;

/// <summary>
///     Manages Wayland <c>wl_data_device</c>, <c>wl_data_offer</c>, and <c>wl_data_source</c> for both clipboard selection and drag-and-drop delivery.
/// </summary>
internal sealed unsafe class WaylandDataDevice : IDisposable
{
    /// <summary>Preferred UTF-8 plain text MIME type.</summary>
    private const string MimeUtf8 = "text/plain;charset=utf-8";

    /// <summary>Fallback plain text MIME type.</summary>
    private const string MimePlain = "text/plain";

    /// <summary>Standard URI list MIME type for dropped files and links.</summary>
    private const string MimeUriList = "text/uri-list";

    /// <summary>Upper byte limit for single clipboard or drop transfers (8 MiB).</summary>
    private const int MaxTextBytes = 8 * 1024 * 1024;

    /// <summary>Poll timeout budget in milliseconds when receiving peer data.</summary>
    private const int ReadBudgetMs = 500;

    /// <summary>Connected display handle for flushing protocol requests.</summary>
    private readonly nint _display;

    /// <summary>Bound <c>wl_data_device_manager</c> proxy.</summary>
    private readonly nint _dataDeviceManager;

    /// <summary>Negotiated <c>wl_data_device_manager</c> version.</summary>
    private readonly uint _managerVersion;

    /// <summary>Event queue receiving <see cref="WindowEvent.DataDropped"/> events.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>Callback supplying the window's active DPI scale for drop coordinate conversion.</summary>
    private readonly Func<float> _getDpiScale;

    /// <summary>MIME types advertised by each live <c>wl_data_offer</c>.</summary>
    private readonly Dictionary<nint, List<string>> _offerMimes = [];

    /// <summary>Pinned handle passed as user data to native Wayland dispatchers.</summary>
    private readonly GCHandle _selfHandle;

    /// <summary>Bound <c>wl_data_device</c> proxy.</summary>
    private nint _dataDevice;

    /// <summary>Active clipboard <c>wl_data_source</c> owned by this client.</summary>
    private nint _ownedSource;

    /// <summary>Active clipboard selection offer advertised by another client.</summary>
    private nint _currentSelectionOffer;

    /// <summary>Preferred MIME type selected for <see cref="_currentSelectionOffer"/>.</summary>
    private string? _currentSelectionMime;

    /// <summary>Active drag-and-drop offer hovering over this window.</summary>
    private nint _currentDragOffer;

    /// <summary>Selected MIME type accepted for <see cref="_currentDragOffer"/>.</summary>
    private string? _currentDragMime;

    /// <summary>Last logical X coordinate reported during drag motion.</summary>
    private double _dragLogicalX;

    /// <summary>Last logical Y coordinate reported during drag motion.</summary>
    private double _dragLogicalY;

    /// <summary>Managed text copy for the locally owned clipboard selection.</summary>
    private string? _ownedText;

    /// <summary>UTF-8 byte payload served when peers request the owned clipboard selection.</summary>
    private byte[]? _ownedUtf8Bytes;

    /// <summary>Indicates whether this data device has been disposed.</summary>
    private bool _disposed;

    /// <summary>
    ///     Binds a <c>wl_data_device</c> for <paramref name="seat"/> to support clipboard and drag-and-drop.
    /// </summary>
    /// <param name="display">Connected <c>wl_display</c> handle.</param>
    /// <param name="dataDeviceManager">Bound <c>wl_data_device_manager</c> proxy.</param>
    /// <param name="managerVersion">Negotiated manager version.</param>
    /// <param name="seat">Bound <c>wl_seat</c> proxy.</param>
    /// <param name="events">Event queue receiving dropped data events.</param>
    /// <param name="getDpiScale">Delegate reading the current window DPI scale.</param>
    public WaylandDataDevice(
        nint display,
        nint dataDeviceManager,
        uint managerVersion,
        nint seat,
        WaylandEventQueue events,
        Func<float> getDpiScale)
    {
        _display = display;
        _dataDeviceManager = dataDeviceManager;
        _managerVersion = managerVersion;
        _events = events;
        _getDpiScale = getDpiScale;
        _selfHandle = GCHandle.Alloc(this);

        if (_dataDeviceManager == 0 || seat == 0)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[2];
        args[0].O = 0;
        args[1].O = seat;
        nint dataDevice = WaylandBindings.MarshalArgs(
            _dataDeviceManager,
            1u,
            WaylandProtocolTables.Instance.WlDataDevice,
            _managerVersion,
            0u,
            args);
        if (dataDevice == 0)
        {
            return;
        }

        _dataDevice = dataDevice;
        _ = WaylandBindings.ProxyAddDispatcher(
            dataDevice,
            &DataDeviceDispatcher,
            null,
            (void*)GCHandle.ToIntPtr(_selfHandle));
    }

    /// <summary>Publishes <paramref name="text"/> as the Wayland clipboard selection for <paramref name="serial"/>.</summary>
    /// <param name="text">UTF-8 clipboard text.</param>
    /// <param name="serial">Recent seat input serial.</param>
    public void SetClipboardText(string text, uint serial)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_disposed)
        {
            return;
        }

        _ownedText = text;
        _ownedUtf8Bytes = Encoding.UTF8.GetBytes(text);

        if (_ownedSource != 0)
        {
            WaylandBindings.MarshalVoid(_ownedSource, 1u, WaylandBindings.MarshalFlagDestroy);
            _ownedSource = 0;
        }

        if (_dataDeviceManager == 0 || _dataDevice == 0)
        {
            return;
        }

        Span<WaylandBindings.WlArgument> srcArgs = stackalloc WaylandBindings.WlArgument[1];
        srcArgs[0].O = 0;
        nint source = WaylandBindings.MarshalArgs(
            _dataDeviceManager,
            0u,
            WaylandProtocolTables.Instance.WlDataSource,
            _managerVersion,
            0u,
            srcArgs);
        if (source == 0)
        {
            return;
        }

        _ownedSource = source;
        _ = WaylandBindings.ProxyAddDispatcher(
            source,
            &DataSourceDispatcher,
            (void*)source,
            (void*)GCHandle.ToIntPtr(_selfHandle));

        OfferMime(source, MimeUtf8);
        OfferMime(source, MimePlain);

        Span<WaylandBindings.WlArgument> selectionArgs = stackalloc WaylandBindings.WlArgument[2];
        selectionArgs[0].O = source;
        selectionArgs[1].U = serial;
        WaylandBindings.MarshalArgs(_dataDevice, 1u, null, WaylandBindings.ProxyGetVersion(_dataDevice), 0u, selectionArgs);

        if (_display != 0)
        {
            _ = WaylandBindings.DisplayFlush(_display);
        }
    }

    /// <summary>Reads the active clipboard plain-text selection, or returns <see langword="null"/> when empty.</summary>
    /// <returns>Clipboard text, or <see langword="null"/>.</returns>
    public string? TryGetClipboardText()
    {
        if (_disposed)
        {
            return null;
        }

        if (_ownedSource != 0 && _ownedText is not null)
        {
            return _ownedText;
        }

        return _currentSelectionOffer != 0 && _currentSelectionMime is not null
            ? ReceiveOfferText(_currentSelectionOffer, _currentSelectionMime)
            : null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        List<nint> offers = [.. _offerMimes.Keys];
        _offerMimes.Clear();
        if (_currentSelectionOffer != 0 && !offers.Contains(_currentSelectionOffer))
        {
            offers.Add(_currentSelectionOffer);
        }

        if (_currentDragOffer != 0 && !offers.Contains(_currentDragOffer))
        {
            offers.Add(_currentDragOffer);
        }

        foreach (nint offer in offers)
        {
            if (offer != 0)
            {
                WaylandBindings.MarshalVoid(offer, 2u, WaylandBindings.MarshalFlagDestroy);
            }
        }

        _currentSelectionOffer = 0;
        _currentSelectionMime = null;
        _currentDragOffer = 0;
        _currentDragMime = null;

        Utf8Marshaler.DestroyProxy(ref _ownedSource, releaseOpcode: 1u, hasDestructor: true);
        _ownedText = null;
        _ownedUtf8Bytes = null;
        Utf8Marshaler.DestroyProxy(ref _dataDevice, releaseOpcode: 2u, hasDestructor: _managerVersion >= 2u);

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Receives UTF-8 text from <paramref name="offer"/> using the specified <paramref name="mime"/> over a POSIX pipe.</summary>
    /// <param name="offer">Active <c>wl_data_offer</c> proxy.</param>
    /// <param name="mime">Advertised MIME type to request.</param>
    /// <returns>Received UTF-8 text, or <see langword="null"/> on pipe failure.</returns>
    private string? ReceiveOfferText(nint offer, string mime)
    {
        if (!PosixPipeTransfer.TryCreatePipe(out int readFd, out int writeFd))
        {
            return null;
        }

        try
        {
            byte* mimePtr = Utf8Marshaler.AllocNullTerminated(mime);
            try
            {
                Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[2];
                args[0].S = mimePtr;
                args[1].H = writeFd;
                WaylandBindings.MarshalArgs(offer, 1u, null, WaylandBindings.ProxyGetVersion(offer), 0u, args);
            }
            finally
            {
                Utf8Marshaler.Free(mimePtr);
            }

            _ = LibcBindings.Close(writeFd);
            writeFd = -1;

            if (_display != 0)
            {
                _ = WaylandBindings.DisplayFlush(_display);
            }

            return PosixPipeTransfer.ReadUtf8Text(readFd, MaxTextBytes, ReadBudgetMs);
        }
        finally
        {
            if (writeFd >= 0)
            {
                _ = LibcBindings.Close(writeFd);
            }

            if (readFd >= 0)
            {
                _ = LibcBindings.Close(readFd);
            }
        }
    }

    /// <summary>Advertises a supported MIME type on a locally owned <c>wl_data_source</c>.</summary>
    /// <param name="source">Data source proxy.</param>
    /// <param name="mime">MIME type string.</param>
    private static void OfferMime(nint source, string mime)
    {
        byte* mimePtr = Utf8Marshaler.AllocNullTerminated(mime);
        try
        {
            Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[1];
            args[0].S = mimePtr;
            WaylandBindings.MarshalArgs(source, 0u, null, WaylandBindings.ProxyGetVersion(source), 0u, args);
        }
        finally
        {
            Utf8Marshaler.Free(mimePtr);
        }
    }

    /// <summary>Selects the preferred plain-text MIME type from a clipboard offer.</summary>
    /// <param name="offer">Target offer proxy.</param>
    /// <returns>Chosen MIME type, or <see langword="null"/> when none are advertised.</returns>
    private string? GetPreferredClipboardMime(nint offer)
    {
        if (!_offerMimes.TryGetValue(offer, out List<string>? mimes) || mimes is null)
        {
            return null;
        }

        if (mimes.Contains(MimeUtf8))
        {
            return MimeUtf8;
        }

        if (mimes.Contains(MimePlain))
        {
            return MimePlain;
        }

        return mimes.Count > 0 ? mimes[0] : null;
    }

    /// <summary>Selects the preferred URI-list or text MIME type for a drag-and-drop offer.</summary>
    /// <param name="offer">Target drag offer proxy.</param>
    /// <returns>Accepted MIME type, or <see langword="null"/> when unsupported.</returns>
    private string? GetPreferredDragMime(nint offer)
    {
        if (!_offerMimes.TryGetValue(offer, out List<string>? mimes) || mimes is null)
        {
            return null;
        }

        if (mimes.Contains(MimeUriList))
        {
            return MimeUriList;
        }

        if (mimes.Contains(MimeUtf8))
        {
            return MimeUtf8;
        }

        return mimes.Contains(MimePlain) ? MimePlain : null;
    }

    /// <summary>Accepts a drag-and-drop offer with the preferred MIME type and copy action.</summary>
    /// <param name="offer">Active drag offer.</param>
    /// <param name="serial">Drag enter serial.</param>
    private void AcceptDragOffer(nint offer, uint serial)
    {
        _currentDragMime = GetPreferredDragMime(offer);
        byte* mimePtr = _currentDragMime is not null ? Utf8Marshaler.AllocNullTerminated(_currentDragMime) : null;
        try
        {
            Span<WaylandBindings.WlArgument> acceptArgs = stackalloc WaylandBindings.WlArgument[2];
            acceptArgs[0].U = serial;
            acceptArgs[1].S = mimePtr;
            WaylandBindings.MarshalArgs(offer, 0u, null, WaylandBindings.ProxyGetVersion(offer), 0u, acceptArgs);
        }
        finally
        {
            Utf8Marshaler.Free(mimePtr);
        }

        if (_managerVersion >= 3u)
        {
            Span<WaylandBindings.WlArgument> actionArgs = stackalloc WaylandBindings.WlArgument[2];
            actionArgs[0].U = _currentDragMime is not null ? WaylandProtocolTables.DndActionCopy : 0u;
            actionArgs[1].U = _currentDragMime is not null ? WaylandProtocolTables.DndActionCopy : 0u;
            WaylandBindings.MarshalArgs(offer, 4u, null, WaylandBindings.ProxyGetVersion(offer), 0u, actionArgs);
        }

        if (_display != 0)
        {
            _ = WaylandBindings.DisplayFlush(_display);
        }
    }

    /// <summary>Receives dropped URI-list or plain text payloads and emits a <see cref="WindowEvent.DataDropped"/> event.</summary>
    private void HandleDrop()
    {
        nint offer = _currentDragOffer;
        string? mime = _currentDragMime;
        if (offer == 0 || mime is null)
        {
            ReleaseDragOffer();
            return;
        }

        string? payload = ReceiveOfferText(offer, mime);
        if (_managerVersion >= 3u)
        {
            WaylandBindings.MarshalVoid(offer, 3u, 0u);
            if (_display != 0)
            {
                _ = WaylandBindings.DisplayFlush(_display);
            }
        }

        ReleaseDragOffer();
        if (string.IsNullOrWhiteSpace(payload))
        {
            return;
        }

        float scale = _getDpiScale();
        int physX = (int)MathF.Round((float)(_dragLogicalX * scale));
        int physY = (int)MathF.Round((float)(_dragLogicalY * scale));

        if (string.Equals(mime, MimeUriList, StringComparison.Ordinal))
        {
            List<string> uris = ParseUriList(payload);
            if (uris.Count > 0)
            {
                _events.Enqueue(new WindowEvent.DataDropped { X = physX, Y = physY, Uris = uris, Text = null });
            }
        }
        else
        {
            _events.Enqueue(new WindowEvent.DataDropped { X = physX, Y = physY, Uris = [], Text = payload });
        }
    }

    /// <summary>Destroys the currently active drag offer and clears drag tracking fields.</summary>
    private void ReleaseDragOffer()
    {
        if (_currentDragOffer != 0)
        {
            nint offer = _currentDragOffer;
            _currentDragOffer = 0;
            _currentDragMime = null;
            _offerMimes.Remove(offer);
            WaylandBindings.MarshalVoid(offer, 2u, WaylandBindings.MarshalFlagDestroy);
        }
    }

    /// <summary>Parses RFC 2483 <c>text/uri-list</c> text into non-comment URI lines.</summary>
    /// <param name="payload">Raw UTF-8 URI list text.</param>
    /// <returns>List of trimmed non-empty URIs.</returns>
    private static List<string> ParseUriList(string payload)
    {
        List<string> uris = [];
        foreach (string rawLine in payload.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            uris.Add(line);
        }

        return uris;
    }

    /// <summary>Resolves the managed <see cref="WaylandDataDevice"/> instance from a Wayland proxy's user data.</summary>
    /// <param name="data">Wayland proxy pointer.</param>
    /// <param name="self">Resolved live instance when available.</param>
    /// <returns><see langword="true"/> if the instance is live and not disposed; otherwise <see langword="false"/>.</returns>
    private static bool TryGetSelf(void* data, out WaylandDataDevice? self)
    {
        self = null;
        if (data == null)
        {
            return false;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)data);
        if (userData == 0)
        {
            return false;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated)
        {
            return false;
        }

        self = handle.Target as WaylandDataDevice;
        return self is not null && !self._disposed;
    }

    /// <summary>Unmanaged dispatcher for <c>wl_data_device</c> offer, drag-and-drop, and selection events.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="data">Target <c>wl_data_device</c> proxy.</param>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="message">Protocol message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int DataDeviceDispatcher(
        void* implementation,
        void* data,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (message == null || args == null || !TryGetSelf(data, out WaylandDataDevice? self) || self is null)
        {
            return 0;
        }

        switch (opcode)
        {
            case 0u: // data_offer(id)
                nint offer = args[0].O;
                if (offer != 0)
                {
                    self._offerMimes[offer] = [];
                    _ = WaylandBindings.ProxyAddDispatcher(offer, &DataOfferDispatcher, (void*)offer, (void*)GCHandle.ToIntPtr(self._selfHandle));
                }

                break;

            case 1u: // enter(serial, surface, x, y, id)
                self.ReleaseDragOffer();
                self._dragLogicalX = WaylandBindings.FixedToDouble(args[2].F);
                self._dragLogicalY = WaylandBindings.FixedToDouble(args[3].F);
                self._currentDragOffer = args[4].O;
                if (self._currentDragOffer != 0)
                {
                    self.AcceptDragOffer(self._currentDragOffer, args[0].U);
                }

                break;

            case 2u: // leave
                self.ReleaseDragOffer();
                break;

            case 3u: // motion(time, x, y)
                self._dragLogicalX = WaylandBindings.FixedToDouble(args[1].F);
                self._dragLogicalY = WaylandBindings.FixedToDouble(args[2].F);
                break;

            case 4u: // drop
                self.HandleDrop();
                break;

            case 5u: // selection(id)
                nint newOffer = args[0].O;
                if (self._currentSelectionOffer != 0 && self._currentSelectionOffer != newOffer)
                {
                    nint previous = self._currentSelectionOffer;
                    WaylandBindings.MarshalVoid(previous, 2u, WaylandBindings.MarshalFlagDestroy);
                    self._offerMimes.Remove(previous);
                }

                self._currentSelectionOffer = newOffer;
                self._currentSelectionMime = newOffer != 0 ? self.GetPreferredClipboardMime(newOffer) : null;
                break;
        }

        return 0;
    }

    /// <summary>Unmanaged dispatcher recording MIME types advertised by a <c>wl_data_offer</c>.</summary>
    /// <param name="implementation">Offer proxy passed as the implementation tag.</param>
    /// <param name="data">Wayland proxy pointer carrying user data.</param>
    /// <param name="opcode">Event opcode (<c>0</c> = offer).</param>
    /// <param name="message">Protocol message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int DataOfferDispatcher(
        void* implementation,
        void* data,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (opcode != 0u || message == null || args == null || !TryGetSelf(data, out WaylandDataDevice? self) || self is null)
        {
            return 0;
        }

        nint offer = (nint)implementation;
        if (offer == 0 || args[0].S == null)
        {
            return 0;
        }

        string? mime = Marshal.PtrToStringUTF8((nint)args[0].S);
        if (mime is null)
        {
            return 0;
        }

        if (!self._offerMimes.TryGetValue(offer, out List<string>? mimes) || mimes is null)
        {
            mimes = [];
            self._offerMimes[offer] = mimes;
        }

        if (!mimes.Contains(mime))
        {
            mimes.Add(mime);
        }

        if (offer == self._currentSelectionOffer)
        {
            self._currentSelectionMime = self.GetPreferredClipboardMime(offer);
        }

        return 0;
    }

    /// <summary>Unmanaged dispatcher handling <c>wl_data_source.send</c> and <c>wl_data_source.cancelled</c> events.</summary>
    /// <param name="implementation">Data source proxy passed as the implementation tag.</param>
    /// <param name="data">Wayland proxy pointer carrying user data.</param>
    /// <param name="opcode">Event opcode (<c>1</c> = send, <c>2</c> = cancelled).</param>
    /// <param name="message">Protocol message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int DataSourceDispatcher(
        void* implementation,
        void* data,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (!TryGetSelf(data, out WaylandDataDevice? self) || self is null)
        {
            return 0;
        }

        if (opcode == 1u && args != null)
        {
            int fd = args[1].H;
            try
            {
                PosixPipeTransfer.WriteBytes(fd, self._ownedUtf8Bytes);
            }
            finally
            {
                _ = LibcBindings.Close(fd);
            }
        }
        else if (opcode == 2u)
        {
            nint source = (nint)implementation;
            if (self._ownedSource != 0 && (source == 0 || source == self._ownedSource))
            {
                nint owned = self._ownedSource;
                self._ownedSource = 0;
                self._ownedText = null;
                self._ownedUtf8Bytes = null;
                WaylandBindings.MarshalVoid(owned, 1u, WaylandBindings.MarshalFlagDestroy);
            }
        }

        return 0;
    }
}
