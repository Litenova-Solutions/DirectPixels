using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Raster.Offscreen;

/// <summary>
///     In-memory <see cref="IClipboard"/> implementation used by headless offscreen windows.
/// </summary>
internal sealed class OffscreenClipboard : IClipboard
{
    /// <summary>
    ///     Current UTF-8 clipboard text, or <see langword="null"/> when empty.
    /// </summary>
    private string? _text;

    /// <inheritdoc />
    public string? TryGetText()
        => _text;

    /// <inheritdoc />
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
    }
}
