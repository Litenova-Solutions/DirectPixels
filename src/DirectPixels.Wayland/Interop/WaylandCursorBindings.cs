using System.Runtime.InteropServices;

namespace DirectPixels.Wayland.Interop;

/// <summary>
///     Source-generated P/Invoke bindings to <c>libwayland-cursor.so.0</c> used when <c>wp_cursor_shape_manager_v1</c> is unavailable.
/// </summary>
internal static unsafe partial class WaylandCursorBindings
{
    /// <summary>Synchronization lock guarding one-time library probing.</summary>
    private static readonly Lock LoadLock = new();

    /// <summary>Indicates whether probing has already executed.</summary>
    private static bool loadAttempted;

    /// <summary>Indicates whether <c>libwayland-cursor.so.0</c> loaded successfully.</summary>
    private static bool isLoaded;

    /// <summary>
    ///     Attempts to load <c>libwayland-cursor.so.0</c> once without throwing on failure.
    /// </summary>
    /// <returns><see langword="true"/> when cursor theme loading is available; otherwise <see langword="false"/>.</returns>
    public static bool TryEnsureLoaded()
    {
        lock (LoadLock)
        {
            if (loadAttempted)
            {
                return isLoaded;
            }

            loadAttempted = true;
            isLoaded = NativeLibrary.TryLoad("libwayland-cursor.so.0", out _);
            return isLoaded;
        }
    }

    /// <summary>Loads an XCursor theme backed by <paramref name="shm"/>.</summary>
    /// <param name="name">Optional cursor theme name, or <see langword="null"/> for the default theme.</param>
    /// <param name="size">Desired cursor nominal size in pixels.</param>
    /// <param name="shm">Bound <c>wl_shm</c> proxy.</param>
    /// <returns>Native cursor theme handle, or zero on failure.</returns>
    [LibraryImport("libwayland-cursor.so.0", EntryPoint = "wl_cursor_theme_load", StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint ThemeLoad(string? name, int size, nint shm);

    /// <summary>Destroys a cursor theme allocated by <see cref="ThemeLoad"/>.</summary>
    /// <param name="theme">Cursor theme handle.</param>
    [LibraryImport("libwayland-cursor.so.0", EntryPoint = "wl_cursor_theme_destroy")]
    public static partial void ThemeDestroy(nint theme);

    /// <summary>Looks up a named cursor inside <paramref name="theme"/>.</summary>
    /// <param name="theme">Loaded cursor theme handle.</param>
    /// <param name="name">XCursor glyph name such as <c>left_ptr</c>.</param>
    /// <returns>Pointer to the cursor descriptor, or <see langword="null"/> when absent.</returns>
    [LibraryImport("libwayland-cursor.so.0", EntryPoint = "wl_cursor_theme_get_cursor", StringMarshalling = StringMarshalling.Utf8)]
    public static partial WlCursor* ThemeGetCursor(nint theme, string name);

    /// <summary>Returns the <c>wl_buffer</c> proxy associated with a cursor frame image.</summary>
    /// <param name="image">Pointer to a cursor frame image.</param>
    /// <returns>Backing <c>wl_buffer</c> proxy handle.</returns>
    [LibraryImport("libwayland-cursor.so.0", EntryPoint = "wl_cursor_image_get_buffer")]
    public static partial nint ImageGetBuffer(WlCursorImage* image);

    /// <summary>Native <c>struct wl_cursor_image</c> frame metrics.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WlCursorImage
    {
        /// <summary>Cursor bitmap width in pixels.</summary>
        public uint Width;

        /// <summary>Cursor bitmap height in pixels.</summary>
        public uint Height;

        /// <summary>Horizontal hotspot offset in pixels.</summary>
        public uint HotspotX;

        /// <summary>Vertical hotspot offset in pixels.</summary>
        public uint HotspotY;

        /// <summary>Animation frame delay in milliseconds.</summary>
        public uint Delay;
    }

    /// <summary>Native <c>struct wl_cursor</c> animation collection.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WlCursor
    {
        /// <summary>Number of frames in <see cref="Images"/>.</summary>
        public uint ImageCount;

        /// <summary>Pointer to an array of cursor frame pointers.</summary>
        public WlCursorImage** Images;

        /// <summary>Null-terminated UTF-8 cursor name.</summary>
        public byte* Name;
    }
}
