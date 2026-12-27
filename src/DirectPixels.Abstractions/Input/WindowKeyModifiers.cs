namespace DirectPixels.Abstractions.Input;

/// <summary>
///     Bitmask of modifier keys held when a keyboard or pointer event occurred.
/// </summary>
[Flags]
public enum WindowKeyModifiers : byte
{
    /// <summary>
    ///     No modifier keys are held.
    /// </summary>
    None = 0,

    /// <summary>
    ///     Left or right Shift key is held.
    /// </summary>
    Shift = 1 << 0,

    /// <summary>
    ///     Left or right Control key is held.
    /// </summary>
    Control = 1 << 1,

    /// <summary>
    ///     Alt or Option key is held.
    /// </summary>
    Alt = 1 << 2,

    /// <summary>
    ///     Super, Meta, Command, or Windows key is held.
    /// </summary>
    Super = 1 << 3,
}
