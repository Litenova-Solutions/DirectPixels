namespace DirectPixels.Abstractions.Windowing;

/// <summary>
///     Reads and writes plain UTF-8 text on the host system clipboard.
/// </summary>
public interface IClipboard
{
    /// <summary>
    ///     Reads current UTF-8 text from the system clipboard, or returns <see langword="null"/> when empty or unavailable.
    /// </summary>
    /// <returns>The clipboard text, or <see langword="null"/> if no plain-text selection is available.</returns>
    string? TryGetText();

    /// <summary>
    ///     Publishes <paramref name="text"/> as the active plain-text clipboard selection.
    /// </summary>
    /// <param name="text">UTF-8 text to place on the clipboard.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    void SetText(string text);
}
