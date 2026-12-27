using System.Runtime.InteropServices;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Source-generated P/Invoke bindings to <c>libxkbcommon.so.0</c> for keymap compilation and keycode-to-UTF-8 translation.
/// </summary>
internal static unsafe partial class XkbBindings
{
    /// <summary>Synchronization lock guarding one-time library probing.</summary>
    private static readonly Lock LoadLock = new();

    /// <summary>Indicates whether probing has already executed.</summary>
    private static bool loadAttempted;

    /// <summary>Indicates whether <c>libxkbcommon.so.0</c> loaded successfully.</summary>
    private static bool isLoaded;

    /// <summary>Default XKB context creation flags.</summary>
    public const int ContextNoFlags = 0;

    /// <summary>Text-based XKB keymap format version 1.</summary>
    public const int KeymapFormatTextV1 = 1;

    /// <summary>Default XKB keymap compilation flags.</summary>
    public const int KeymapCompileNoFlags = 0;

    /// <summary>Modifier state mask selecting effective modifiers.</summary>
    public const int StateModEffective = 1 << 3;

    /// <summary>
    ///     Attempts to load <c>libxkbcommon.so.0</c> once without throwing on failure.
    /// </summary>
    /// <returns><see langword="true"/> when XKB support is loaded; otherwise <see langword="false"/>.</returns>
    public static bool TryEnsureLoaded()
    {
        lock (LoadLock)
        {
            if (loadAttempted)
            {
                return isLoaded;
            }

            loadAttempted = true;
            isLoaded = NativeLibrary.TryLoad("libxkbcommon.so.0", out _);
            return isLoaded;
        }
    }

    /// <summary>Creates a new <c>xkb_context</c>.</summary>
    /// <param name="flags">Creation flags.</param>
    /// <returns>Native context handle, or zero on failure.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_context_new")]
    public static partial nint ContextNew(int flags);

    /// <summary>Decrements the reference count of an <c>xkb_context</c>.</summary>
    /// <param name="context">Context handle.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_context_unref")]
    public static partial void ContextUnref(nint context);

    /// <summary>Compiles an <c>xkb_keymap</c> from a null-terminated text description.</summary>
    /// <param name="context">Parent XKB context.</param>
    /// <param name="str">Null-terminated keymap string pointer.</param>
    /// <param name="format">Keymap text format identifier.</param>
    /// <param name="flags">Compilation flags.</param>
    /// <returns>Native keymap handle, or zero on error.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_new_from_string")]
    public static partial nint KeymapNewFromString(nint context, byte* str, int format, int flags);

    /// <summary>Decrements the reference count of an <c>xkb_keymap</c>.</summary>
    /// <param name="keymap">Keymap handle.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_unref")]
    public static partial void KeymapUnref(nint keymap);

    /// <summary>Creates a new <c>xkb_state</c> tracker for <paramref name="keymap"/>.</summary>
    /// <param name="keymap">Compiled keymap handle.</param>
    /// <returns>Native state handle, or zero on failure.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_new")]
    public static partial nint StateNew(nint keymap);

    /// <summary>Decrements the reference count of an <c>xkb_state</c>.</summary>
    /// <param name="state">State handle.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_unref")]
    public static partial void StateUnref(nint state);

    /// <summary>Synchronizes modifier and layout masks from a <c>wl_keyboard.modifiers</c> event.</summary>
    /// <param name="state">State handle.</param>
    /// <param name="depressedMods">Depressed modifier mask.</param>
    /// <param name="latchedMods">Latched modifier mask.</param>
    /// <param name="lockedMods">Locked modifier mask.</param>
    /// <param name="depressedLayout">Depressed layout index.</param>
    /// <param name="latchedLayout">Latched layout index.</param>
    /// <param name="lockedLayout">Locked layout index.</param>
    /// <returns>Changed component mask.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_update_mask")]
    public static partial uint StateUpdateMask(nint state, uint depressedMods, uint latchedMods, uint lockedMods, uint depressedLayout, uint latchedLayout, uint lockedLayout);

    /// <summary>Resolves the single XKB keysym produced by <paramref name="key"/> in the active state.</summary>
    /// <param name="state">State handle.</param>
    /// <param name="key">XKB keycode (<c>evdev + 8</c>).</param>
    /// <returns>Resolved XKB keysym, or zero.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_key_get_one_sym")]
    public static partial uint StateKeyGetOneSym(nint state, uint key);

    /// <summary>Formats the UTF-8 character sequence produced by <paramref name="key"/> into <paramref name="buffer"/>.</summary>
    /// <param name="state">State handle.</param>
    /// <param name="key">XKB keycode (<c>evdev + 8</c>).</param>
    /// <param name="buffer">Destination UTF-8 buffer.</param>
    /// <param name="size">Buffer capacity in bytes.</param>
    /// <returns>Number of UTF-8 bytes written excluding the NUL terminator.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_key_get_utf8")]
    public static partial int StateKeyGetUtf8(nint state, uint key, byte* buffer, nuint size);

    /// <summary>Checks whether a named modifier (such as <c>Shift</c> or <c>Control</c>) is active.</summary>
    /// <param name="state">State handle.</param>
    /// <param name="name">XKB modifier name.</param>
    /// <param name="type">Modifier component type mask.</param>
    /// <returns><c>1</c> if active, <c>0</c> if inactive, or <c>-1</c> if unknown.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_mod_name_is_active", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int StateModNameIsActive(nint state, string name, int type);
}
