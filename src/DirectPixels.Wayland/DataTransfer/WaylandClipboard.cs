using DirectPixels.Abstractions.Windowing;

namespace DirectPixels.Wayland.DataTransfer;

/// <summary>
///     <see cref="IClipboard"/> facade delegating text reads and writes to <see cref="WaylandDataDevice"/>.
/// </summary>
internal sealed class WaylandClipboard : IClipboard
{
    /// <summary>Underlying Wayland data device, or <see langword="null"/> when unavailable.</summary>
    private readonly WaylandDataDevice? _dataDevice;

    /// <summary>Delegate retrieving the most recent Wayland seat input serial.</summary>
    private readonly Func<uint> _getSerial;

    /// <summary>
    ///     Initializes a Wayland clipboard adapter.
    /// </summary>
    /// <param name="dataDevice">Optional data device backing clipboard transfers.</param>
    /// <param name="getSerial">Delegate providing the latest seat input serial.</param>
    public WaylandClipboard(WaylandDataDevice? dataDevice, Func<uint> getSerial)
    {
        _dataDevice = dataDevice;
        _getSerial = getSerial;
    }

    /// <inheritdoc />
    public string? TryGetText()
        => _dataDevice?.TryGetClipboardText();

    /// <inheritdoc />
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _dataDevice?.SetClipboardText(text, _getSerial());
    }
}
