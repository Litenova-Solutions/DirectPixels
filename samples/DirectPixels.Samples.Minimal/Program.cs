using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using DirectPixels.Wayland;

IWindowFactory waylandFactory = WaylandWindowFactory.CreateDefault();
IWindowFactory factory = waylandFactory.IsAvailable ? waylandFactory : OffscreenWindowFactory.CreateDefault();

using IWindow window = factory.CreateWindow(new WindowOptions
{
    Title = "DirectPixels Minimal Sample",
    AppId = "directpixels.minimal",
    LogicalWidth = 800,
    LogicalHeight = 480,
});

bool running = true;
bool dirty = true;
int accentX = 48;

while (running)
{
    while (window.Events.TryPoll(out WindowEvent? ev))
    {
        switch (ev)
        {
            case WindowEvent.CloseRequested:
            case WindowEvent.KeyDown { Key: WindowKey.Escape }:
                running = false;
                break;

            case WindowEvent.Resized:
            case WindowEvent.Exposed:
                dirty = true;
                break;

            case WindowEvent.PointerMove move:
                accentX = Math.Clamp(move.X - 60, 24, Math.Max(24, window.Canvas.Width - 144));
                dirty = true;
                break;
        }
    }

    if (dirty && !window.IsFramePending)
    {
        window.PrepareFrame();
        window.Canvas.Clear(new PixelColor(20, 22, 28));
        window.Canvas.FillRect(accentX, 48, 120, 72, new PixelColor(72, 160, 255));
        window.Present();
        dirty = false;
    }

    if (!waylandFactory.IsAvailable)
    {
        break;
    }

    _ = window.Events.Wait(timeoutMilliseconds: 100, out _);
}
