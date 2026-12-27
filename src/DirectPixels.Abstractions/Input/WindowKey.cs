namespace DirectPixels.Abstractions.Input;

/// <summary>
///     Platform-independent logical keyboard key identifiers translated from OS keycodes or compositor keysyms.
/// </summary>
public enum WindowKey : byte
{
    /// <summary>Unmapped or unrecognized key.</summary>
    Unknown = 0,

    /// <summary>Escape key.</summary>
    Escape,

    /// <summary>Return or Enter key.</summary>
    Enter,

    /// <summary>Tab key.</summary>
    Tab,

    /// <summary>Backspace key.</summary>
    Backspace,

    /// <summary>Insert key.</summary>
    Insert,

    /// <summary>Forward delete key.</summary>
    Delete,

    /// <summary>Left arrow key.</summary>
    Left,

    /// <summary>Right arrow key.</summary>
    Right,

    /// <summary>Up arrow key.</summary>
    Up,

    /// <summary>Down arrow key.</summary>
    Down,

    /// <summary>Home key.</summary>
    Home,

    /// <summary>End key.</summary>
    End,

    /// <summary>Page Up key.</summary>
    PageUp,

    /// <summary>Page Down key.</summary>
    PageDown,

    /// <summary>Space bar.</summary>
    Space,

    /// <summary>Comma (<c>,</c>) key.</summary>
    Comma,

    /// <summary>Period (<c>.</c>) key.</summary>
    Period,

    /// <summary>Semicolon (<c>;</c>) key.</summary>
    Semicolon,

    /// <summary>Apostrophe or single quote (<c>'</c>) key.</summary>
    Quote,

    /// <summary>Grave accent or backtick (<c>`</c>) key.</summary>
    Grave,

    /// <summary>Backslash (<c>\</c>) key.</summary>
    Backslash,

    /// <summary>Forward slash (<c>/</c>) key.</summary>
    Slash,

    /// <summary>Colon (<c>:</c>) key.</summary>
    Colon,

    /// <summary>Question mark (<c>?</c>) key.</summary>
    Question,

    /// <summary>Left square bracket (<c>[</c>) key.</summary>
    LeftBracket,

    /// <summary>Right square bracket (<c>]</c>) key.</summary>
    RightBracket,

    /// <summary>Plus or equals (<c>+</c> / <c>=</c>) key.</summary>
    Plus,

    /// <summary>Minus or underscore (<c>-</c> / <c>_</c>) key.</summary>
    Minus,

    /// <summary>Caps Lock key.</summary>
    CapsLock,

    /// <summary>Print Screen key.</summary>
    PrintScreen,

    /// <summary>Pause or Break key.</summary>
    Pause,

    /// <summary>Left Shift modifier key.</summary>
    LeftShift,

    /// <summary>Right Shift modifier key.</summary>
    RightShift,

    /// <summary>Left Control modifier key.</summary>
    LeftControl,

    /// <summary>Right Control modifier key.</summary>
    RightControl,

    /// <summary>Left Alt or Option modifier key.</summary>
    LeftAlt,

    /// <summary>Right Alt or AltGr modifier key.</summary>
    RightAlt,

    /// <summary>Left Super, Windows, or Command modifier key.</summary>
    LeftSuper,

    /// <summary>Right Super, Windows, or Command modifier key.</summary>
    RightSuper,

    /// <summary>Digit 0 key.</summary>
    Digit0,

    /// <summary>Digit 1 key.</summary>
    Digit1,

    /// <summary>Digit 2 key.</summary>
    Digit2,

    /// <summary>Digit 3 key.</summary>
    Digit3,

    /// <summary>Digit 4 key.</summary>
    Digit4,

    /// <summary>Digit 5 key.</summary>
    Digit5,

    /// <summary>Digit 6 key.</summary>
    Digit6,

    /// <summary>Digit 7 key.</summary>
    Digit7,

    /// <summary>Digit 8 key.</summary>
    Digit8,

    /// <summary>Digit 9 key.</summary>
    Digit9,

    /// <summary>Letter A key.</summary>
    A,

    /// <summary>Letter B key.</summary>
    B,

    /// <summary>Letter C key.</summary>
    C,

    /// <summary>Letter D key.</summary>
    D,

    /// <summary>Letter E key.</summary>
    E,

    /// <summary>Letter F key.</summary>
    F,

    /// <summary>Letter G key.</summary>
    G,

    /// <summary>Letter H key.</summary>
    H,

    /// <summary>Letter I key.</summary>
    I,

    /// <summary>Letter J key.</summary>
    J,

    /// <summary>Letter K key.</summary>
    K,

    /// <summary>Letter L key.</summary>
    L,

    /// <summary>Letter M key.</summary>
    M,

    /// <summary>Letter N key.</summary>
    N,

    /// <summary>Letter O key.</summary>
    O,

    /// <summary>Letter P key.</summary>
    P,

    /// <summary>Letter Q key.</summary>
    Q,

    /// <summary>Letter R key.</summary>
    R,

    /// <summary>Letter S key.</summary>
    S,

    /// <summary>Letter T key.</summary>
    T,

    /// <summary>Letter U key.</summary>
    U,

    /// <summary>Letter V key.</summary>
    V,

    /// <summary>Letter W key.</summary>
    W,

    /// <summary>Letter X key.</summary>
    X,

    /// <summary>Letter Y key.</summary>
    Y,

    /// <summary>Letter Z key.</summary>
    Z,

    /// <summary>Function key F1.</summary>
    F1,

    /// <summary>Function key F2.</summary>
    F2,

    /// <summary>Function key F3.</summary>
    F3,

    /// <summary>Function key F4.</summary>
    F4,

    /// <summary>Function key F5.</summary>
    F5,

    /// <summary>Function key F6.</summary>
    F6,

    /// <summary>Function key F7.</summary>
    F7,

    /// <summary>Function key F8.</summary>
    F8,

    /// <summary>Function key F9.</summary>
    F9,

    /// <summary>Function key F10.</summary>
    F10,

    /// <summary>Function key F11.</summary>
    F11,

    /// <summary>Function key F12.</summary>
    F12,
}
