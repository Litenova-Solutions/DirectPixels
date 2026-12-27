using System.Text;
using DirectPixels.Abstractions.Input;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Owns the <c>libxkbcommon</c> context, keymap, and modifier state, translating Linux evdev keycodes into logical keys and UTF-8 text.
/// </summary>
internal sealed unsafe class XkbKeyboardState : IDisposable
{
    /// <summary>Native <c>xkb_context</c> handle.</summary>
    private nint _context;

    /// <summary>Native compiled <c>xkb_keymap</c> handle.</summary>
    private nint _keymap;

    /// <summary>Native <c>xkb_state</c> handle.</summary>
    private nint _state;

    /// <summary>Indicates whether XKB resources have been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes an XKB context when <c>libxkbcommon.so.0</c> is available on the host.</summary>
    public XkbKeyboardState()
    {
        if (XkbBindings.TryEnsureLoaded())
        {
            _context = XkbBindings.ContextNew(XkbBindings.ContextNoFlags);
        }
    }

    /// <summary>Currently active modifier keys synchronized from the compositor.</summary>
    public WindowKeyModifiers CurrentModifiers { get; private set; }

    /// <summary>Compiles a new XKB keymap from the compositor-supplied file descriptor and closes <paramref name="fd"/>.</summary>
    /// <param name="format">Wayland keymap format identifier.</param>
    /// <param name="fd">Readable keymap file descriptor owned by this call.</param>
    /// <param name="size">Keymap byte length.</param>
    public void LoadKeymap(uint format, int fd, uint size)
    {
        try
        {
            if (_disposed || format != WaylandProtocolTables.KeyboardKeymapFormatXkbV1 || _context == 0 || size == 0)
            {
                return;
            }

            nint mapping = LibcBindings.Mmap(0, size, LibcBindings.ProtRead, LibcBindings.MapPrivate, fd, 0);
            if (mapping == 0 || mapping == LibcBindings.MapFailed)
            {
                return;
            }

            try
            {
                nint newKeymap = XkbBindings.KeymapNewFromString(
                    _context,
                    (byte*)mapping,
                    XkbBindings.KeymapFormatTextV1,
                    XkbBindings.KeymapCompileNoFlags);
                if (newKeymap == 0)
                {
                    return;
                }

                nint newState = XkbBindings.StateNew(newKeymap);
                if (newState == 0)
                {
                    XkbBindings.KeymapUnref(newKeymap);
                    return;
                }

                if (_state != 0)
                {
                    XkbBindings.StateUnref(_state);
                }

                if (_keymap != 0)
                {
                    XkbBindings.KeymapUnref(_keymap);
                }

                _keymap = newKeymap;
                _state = newState;
                CurrentModifiers = WindowKeyModifiers.None;
            }
            finally
            {
                _ = LibcBindings.Munmap(mapping, size);
            }
        }
        finally
        {
            _ = LibcBindings.Close(fd);
        }
    }

    /// <summary>Updates the effective modifier state from a <c>wl_keyboard.modifiers</c> event.</summary>
    /// <param name="depressed">Depressed modifier bitmask.</param>
    /// <param name="latched">Latched modifier bitmask.</param>
    /// <param name="locked">Locked modifier bitmask.</param>
    /// <param name="group">Active keyboard layout group index.</param>
    public void UpdateModifiers(uint depressed, uint latched, uint locked, uint group)
    {
        if (_disposed || _state == 0)
        {
            return;
        }

        _ = XkbBindings.StateUpdateMask(_state, depressed, latched, locked, 0u, 0u, group);

        WindowKeyModifiers modifiers = WindowKeyModifiers.None;
        if (XkbBindings.StateModNameIsActive(_state, "Shift", XkbBindings.StateModEffective) != 0)
        {
            modifiers |= WindowKeyModifiers.Shift;
        }

        if (XkbBindings.StateModNameIsActive(_state, "Control", XkbBindings.StateModEffective) != 0)
        {
            modifiers |= WindowKeyModifiers.Control;
        }

        if (XkbBindings.StateModNameIsActive(_state, "Mod1", XkbBindings.StateModEffective) != 0)
        {
            modifiers |= WindowKeyModifiers.Alt;
        }

        if (XkbBindings.StateModNameIsActive(_state, "Mod4", XkbBindings.StateModEffective) != 0)
        {
            modifiers |= WindowKeyModifiers.Super;
        }

        CurrentModifiers = modifiers;
    }

    /// <summary>Translates a Linux evdev keycode into a <see cref="WindowKey"/>, modifier mask, and optional printable UTF-8 text.</summary>
    /// <param name="evdevKeycode">Raw Linux evdev keycode from <c>wl_keyboard.key</c>.</param>
    /// <param name="key">Resolved logical key.</param>
    /// <param name="modifiers">Effective modifier mask.</param>
    /// <param name="utf8Text">Printable text when no shortcut modifier is active; otherwise <see langword="null"/>.</param>
    /// <param name="isModifier"><see langword="true"/> if the key is a modifier key.</param>
    public void TranslateKey(
        uint evdevKeycode,
        out WindowKey key,
        out WindowKeyModifiers modifiers,
        out string? utf8Text,
        out bool isModifier)
    {
        uint xkbKeycode = evdevKeycode + 8u;
        uint keysym = _state != 0 ? XkbBindings.StateKeyGetOneSym(_state, xkbKeycode) : 0u;
        isModifier = XkbKeysymMap.IsModifierKeysym(keysym);
        key = XkbKeysymMap.Map(keysym);
        modifiers = CurrentModifiers;
        utf8Text = null;

        if (_state == 0 || keysym == 0u)
        {
            return;
        }

        if ((modifiers & (WindowKeyModifiers.Control | WindowKeyModifiers.Alt | WindowKeyModifiers.Super)) != 0)
        {
            return;
        }

        Span<byte> buffer = stackalloc byte[64];
        fixed (byte* bufferPtr = buffer)
        {
            int written = XkbBindings.StateKeyGetUtf8(_state, xkbKeycode, bufferPtr, (nuint)buffer.Length);
            if (written <= 0)
            {
                return;
            }

            int count = Math.Min(written, buffer.Length);
            string text = Encoding.UTF8.GetString(buffer.Slice(0, count));
            if (text.Length == 0)
            {
                return;
            }

            foreach (char character in text)
            {
                if (character < 0x20 || character == 0x7F)
                {
                    return;
                }
            }

            utf8Text = text;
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
        CurrentModifiers = WindowKeyModifiers.None;

        if (_state != 0)
        {
            XkbBindings.StateUnref(_state);
            _state = 0;
        }

        if (_keymap != 0)
        {
            XkbBindings.KeymapUnref(_keymap);
            _keymap = 0;
        }

        if (_context != 0)
        {
            XkbBindings.ContextUnref(_context);
            _context = 0;
        }
    }
}
