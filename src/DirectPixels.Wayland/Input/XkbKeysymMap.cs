using DirectPixels.Abstractions.Input;

namespace DirectPixels.Wayland.Input;

/// <summary>
///     Maps raw <c>libxkbcommon</c> keysym codes to platform-independent <see cref="WindowKey"/> identifiers.
/// </summary>
internal static class XkbKeysymMap
{
    /// <summary>
    ///     Translates an XKB keysym to its corresponding <see cref="WindowKey"/>, or <see cref="WindowKey.Unknown"/> when unmapped.
    /// </summary>
    /// <param name="keysym">Raw XKB keysym value.</param>
    /// <returns>Mapped logical key identifier.</returns>
    public static WindowKey Map(uint keysym)
    {
        if (keysym >= 0x61u && keysym <= 0x7Au)
        {
            return (WindowKey)((int)WindowKey.A + (int)(keysym - 0x61u));
        }

        if (keysym >= 0x41u && keysym <= 0x5Au)
        {
            return (WindowKey)((int)WindowKey.A + (int)(keysym - 0x41u));
        }

        if (keysym >= 0x30u && keysym <= 0x39u)
        {
            return (WindowKey)((int)WindowKey.Digit0 + (int)(keysym - 0x30u));
        }

        if (keysym >= 0xFFB0u && keysym <= 0xFFB9u)
        {
            return (WindowKey)((int)WindowKey.Digit0 + (int)(keysym - 0xFFB0u));
        }

        if (keysym >= 0xFFBEu && keysym <= 0xFFC9u)
        {
            return (WindowKey)((int)WindowKey.F1 + (int)(keysym - 0xFFBEu));
        }

        return keysym switch
        {
            0xFF1B => WindowKey.Escape,
            0xFF0D or 0xFF8D => WindowKey.Enter,
            0xFF09 or 0xFE20 => WindowKey.Tab,
            0xFF08 => WindowKey.Backspace,
            0xFF63 => WindowKey.Insert,
            0xFFFF => WindowKey.Delete,
            0xFF51 => WindowKey.Left,
            0xFF52 => WindowKey.Up,
            0xFF53 => WindowKey.Right,
            0xFF54 => WindowKey.Down,
            0xFF50 => WindowKey.Home,
            0xFF57 => WindowKey.End,
            0xFF55 => WindowKey.PageUp,
            0xFF56 => WindowKey.PageDown,
            0x0020 => WindowKey.Space,
            0x2C => WindowKey.Comma,
            0x2E => WindowKey.Period,
            0x3B => WindowKey.Semicolon,
            0x27 => WindowKey.Quote,
            0x60 => WindowKey.Grave,
            0x5C => WindowKey.Backslash,
            0x2F => WindowKey.Slash,
            0x3A => WindowKey.Colon,
            0x3F => WindowKey.Question,
            0x5B => WindowKey.LeftBracket,
            0x5D => WindowKey.RightBracket,
            0x2B or 0x3D or 0xFFAB => WindowKey.Plus,
            0x2D or 0x5F or 0xFFAD => WindowKey.Minus,
            0xFFE5 => WindowKey.CapsLock,
            0xFF61 => WindowKey.PrintScreen,
            0xFF13 => WindowKey.Pause,
            0xFFE1 => WindowKey.LeftShift,
            0xFFE2 => WindowKey.RightShift,
            0xFFE3 => WindowKey.LeftControl,
            0xFFE4 => WindowKey.RightControl,
            0xFFE9 => WindowKey.LeftAlt,
            0xFFEA or 0xFE03 => WindowKey.RightAlt,
            0xFFEB => WindowKey.LeftSuper,
            0xFFEC => WindowKey.RightSuper,
            _ => WindowKey.Unknown,
        };
    }

    /// <summary>
    ///     Checks whether <paramref name="keysym"/> represents a modifier key (Shift, Control, Alt, Super, CapsLock, etc.).
    /// </summary>
    /// <param name="keysym">Raw XKB keysym value.</param>
    /// <returns><see langword="true"/> for modifier keysyms; otherwise <see langword="false"/>.</returns>
    public static bool IsModifierKeysym(uint keysym)
        => (keysym >= 0xFFE1u && keysym <= 0xFFEEu) || keysym == 0xFE03u;
}
