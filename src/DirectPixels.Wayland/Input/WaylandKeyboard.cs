using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DirectPixels.Abstractions.Input;
using DirectPixels.Wayland.Connection;
using DirectPixels.Wayland.Interop;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Owns the <c>wl_keyboard</c> proxy, dispatches key down/up, text, and focus events through <see cref="XkbKeyboardState"/>, and manages key auto-repeat.
/// </summary>
internal sealed unsafe class WaylandKeyboard : IDisposable
{
    /// <summary>Event queue receiving keyboard and focus events.</summary>
    private readonly WaylandEventQueue _events;

    /// <summary>XKB keymap and modifier state.</summary>
    private readonly XkbKeyboardState _xkb = new();

    /// <summary>Negotiated <c>wl_seat</c> protocol version.</summary>
    private readonly uint _seatVersion;

    /// <summary>Pinned handle passed as dispatcher user data.</summary>
    private GCHandle _selfHandle;

    /// <summary>Bound <c>wl_keyboard</c> proxy.</summary>
    private nint _keyboardProxy;

    /// <summary>Compositor key-repeat rate in repeats per second.</summary>
    private int _repeatRate;

    /// <summary>Initial delay in milliseconds before key repeat begins.</summary>
    private int _repeatDelayMs;

    /// <summary>Evdev keycode currently repeating.</summary>
    private uint _repeatKeycode;

    /// <summary>Whether a key is actively repeating.</summary>
    private bool _hasRepeatKey;

    /// <summary>Tick timestamp when the next repeat should fire.</summary>
    private long _nextRepeatMs;

    /// <summary>Indicates whether the keyboard proxy has been disposed.</summary>
    private bool _disposed;

    /// <summary>Binds <c>wl_keyboard</c> on <paramref name="seat"/>.</summary>
    /// <param name="seat">Bound <c>wl_seat</c> proxy.</param>
    /// <param name="seatVersion">Negotiated seat version.</param>
    /// <param name="events">Event queue receiving translated keyboard events.</param>
    public WaylandKeyboard(nint seat, uint seatVersion, WaylandEventQueue events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _events = events;
        _seatVersion = seatVersion;
        _selfHandle = GCHandle.Alloc(this);

        Span<WaylandBindings.WlArgument> args = stackalloc WaylandBindings.WlArgument[1];
        args[0].O = 0;
        _keyboardProxy = WaylandBindings.MarshalArgs(seat, 1u, WaylandProtocolTables.Instance.WlKeyboard, seatVersion, 0u, args);
        if (_keyboardProxy != 0)
        {
            _ = WaylandBindings.ProxyAddDispatcher(
                _keyboardProxy,
                &KeyboardDispatcher,
                null,
                (void*)GCHandle.ToIntPtr(_selfHandle));
        }
    }

    /// <summary>Currently active keyboard modifier flags.</summary>
    public WindowKeyModifiers CurrentModifiers => _xkb.CurrentModifiers;

    /// <summary>Most recent keyboard input serial reported by the compositor.</summary>
    public uint LastInputSerial { get; private set; }

    /// <summary>Computes milliseconds until the next key repeat should fire, or <c>-1</c> when no key is repeating.</summary>
    /// <param name="nowMs">Current monotonic tick count in milliseconds.</param>
    /// <returns>Milliseconds to wait before repeating, or <c>-1</c>.</returns>
    public int GetRepeatWaitMs(long nowMs)
    {
        if (!_hasRepeatKey || _repeatRate <= 0)
        {
            return -1;
        }

        long wait = _nextRepeatMs - nowMs;
        if (wait <= 0)
        {
            return 0;
        }

        return wait > int.MaxValue ? int.MaxValue : (int)wait;
    }

    /// <summary>Emits any due repeated key and text events based on the current tick count.</summary>
    public void FlushRepeats()
    {
        if (_disposed || !_hasRepeatKey || _repeatRate <= 0)
        {
            return;
        }

        long nowMs = Environment.TickCount64;
        long intervalMs = Math.Max(1, 1000 / _repeatRate);
        while (_hasRepeatKey && nowMs >= _nextRepeatMs)
        {
            _nextRepeatMs += intervalMs;
            _xkb.TranslateKey(_repeatKeycode, out WindowKey key, out WindowKeyModifiers mods, out string? utf8Text, out _);
            if (key != WindowKey.Unknown)
            {
                _events.Enqueue(new WindowEvent.KeyDown { Key = key, Modifiers = mods, IsRepeat = true });
            }

            if (!string.IsNullOrEmpty(utf8Text))
            {
                _events.Enqueue(new WindowEvent.TextInput { Text = utf8Text });
            }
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
        ClearRepeat();
        _xkb.Dispose();
        Utf8Marshaler.DestroyProxy(ref _keyboardProxy, releaseOpcode: 0u, hasDestructor: _seatVersion >= 3u);
        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
        }
    }

    /// <summary>Cancels any active key auto-repeat state.</summary>
    private void ClearRepeat()
    {
        _repeatKeycode = 0u;
        _hasRepeatKey = false;
        _nextRepeatMs = 0L;
    }

    /// <summary>Unmanaged Wayland callback dispatching <c>wl_keyboard</c> events.</summary>
    /// <param name="implementation">Unused implementation tag.</param>
    /// <param name="target">Keyboard proxy pointer.</param>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="message">Message descriptor.</param>
    /// <param name="args">Wire argument array.</param>
    /// <returns>Always <c>0</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int KeyboardDispatcher(
        void* implementation,
        void* target,
        uint opcode,
        WaylandBindings.WlMessage* message,
        WaylandBindings.WlArgument* args)
    {
        if (target == null || args == null)
        {
            return 0;
        }

        nint userData = WaylandBindings.ProxyGetUserData((nint)target);
        if (userData == 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.FromIntPtr(userData);
        if (!handle.IsAllocated || handle.Target is not WaylandKeyboard self || self._disposed)
        {
            return 0;
        }

        self.HandleEvent(opcode, args);
        return 0;
    }

    /// <summary>Processes a single <c>wl_keyboard</c> protocol event.</summary>
    /// <param name="opcode">Event opcode.</param>
    /// <param name="args">Wire arguments.</param>
    private void HandleEvent(uint opcode, WaylandBindings.WlArgument* args)
    {
        switch (opcode)
        {
            case 0u: // keymap(format, fd, size)
                _xkb.LoadKeymap(args[0].U, args[1].H, args[2].U);
                ClearRepeat();
                break;

            case 1u: // enter(serial, surface, keys)
                LastInputSerial = args[0].U;
                _events.Enqueue(new WindowEvent.FocusChanged { IsFocused = true });
                break;

            case 2u: // leave(serial, surface)
                ClearRepeat();
                _events.Enqueue(new WindowEvent.FocusChanged { IsFocused = false });
                break;

            case 3u: // key(serial, time, key, state)
                LastInputSerial = args[0].U;
                uint scancode = args[2].U;
                _xkb.TranslateKey(scancode, out WindowKey key, out WindowKeyModifiers mods, out string? utf8Text, out bool isModifier);
                if (args[3].U == WaylandProtocolTables.KeyStatePressed)
                {
                    if (_repeatRate > 0 && !isModifier)
                    {
                        _repeatKeycode = scancode;
                        _hasRepeatKey = true;
                        _nextRepeatMs = Environment.TickCount64 + _repeatDelayMs;
                    }

                    if (key != WindowKey.Unknown)
                    {
                        _events.Enqueue(new WindowEvent.KeyDown { Key = key, Modifiers = mods, IsRepeat = false });
                    }

                    if (!string.IsNullOrEmpty(utf8Text))
                    {
                        _events.Enqueue(new WindowEvent.TextInput { Text = utf8Text });
                    }
                }
                else
                {
                    if (_hasRepeatKey && scancode == _repeatKeycode)
                    {
                        ClearRepeat();
                    }

                    if (key != WindowKey.Unknown)
                    {
                        _events.Enqueue(new WindowEvent.KeyUp { Key = key, Modifiers = mods });
                    }
                }

                break;

            case 4u: // modifiers(serial, depressed, latched, locked, group)
                _xkb.UpdateModifiers(args[1].U, args[2].U, args[3].U, args[4].U);
                break;

            case 5u: // repeat_info(rate, delay)
                _repeatRate = Math.Max(0, args[0].I);
                _repeatDelayMs = Math.Max(0, args[1].I);
                if (_repeatRate == 0)
                {
                    ClearRepeat();
                }

                break;
        }
    }
}
