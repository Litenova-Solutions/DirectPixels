using System.Diagnostics;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using DirectPixels.Wayland;

long startTimestamp = Stopwatch.GetTimestamp();

using IWindow offscreen = OffscreenWindowFactory.CreateSurface(320, 200);
offscreen.PrepareFrame();
offscreen.Canvas.Clear(new PixelColor(18, 20, 26));
using (offscreen.Canvas.PushClip(new PixelRect(16, 16, 120, 80)))
{
    offscreen.Canvas.FillRect(0, 0, 320, 200, new PixelColor(64, 156, 255, 255));
    offscreen.Canvas.FillRect(20, 20, 60, 40, new PixelColor(255, 255, 255, 128));
}

offscreen.Present();

byte[] rgb = new byte[320 * 200 * 3];
offscreen.Canvas.CopyRgb24To(rgb);

int bgOffset = 0;
int rectOffset = ((24 * 320) + 24) * 3;
if (rgb[bgOffset] != 18 || rgb[bgOffset + 1] != 20 || rgb[bgOffset + 2] != 26)
{
    Console.Error.WriteLine("Offscreen backdrop verification failed.");
    return 1;
}

if (rgb[rectOffset] != 159 || rgb[rectOffset + 1] != 205 || rgb[rectOffset + 2] != 255)
{
    Console.Error.WriteLine($"Offscreen blend verification failed: got ({rgb[rectOffset]}, {rgb[rectOffset + 1]}, {rgb[rectOffset + 2]}).");
    return 1;
}

IWindowFactory wayland = WaylandWindowFactory.CreateDefault();
if (args.Contains("--wayland", StringComparer.Ordinal) && wayland.IsAvailable)
{
    long wlStart = Stopwatch.GetTimestamp();
    using IWindow liveWindow = wayland.CreateWindow(new WindowOptions
    {
        Title = "DirectPixels Wayland Smoke",
        AppId = "directpixels.smoke",
        LogicalWidth = 480,
        LogicalHeight = 320,
    });

    liveWindow.PrepareFrame();
    liveWindow.Canvas.Clear(new PixelColor(24, 28, 36));
    liveWindow.Canvas.FillRect(24, 24, 160, 80, new PixelColor(72, 160, 255));
    liveWindow.Present();
    liveWindow.Chrome.SetTitle("DirectPixels Wayland Smoke OK");
    _ = liveWindow.Events.Wait(timeoutMilliseconds: 16, out _);

    double wlMs = Stopwatch.GetElapsedTime(wlStart).TotalMilliseconds;
    Console.WriteLine($"Wayland live first-frame smoke passed in {wlMs:F2} ms | Logical={liveWindow.Metrics.LogicalSize.Width}x{liveWindow.Metrics.LogicalSize.Height} | Physical={liveWindow.Metrics.PhysicalSize.Width}x{liveWindow.Metrics.PhysicalSize.Height} | Scale={liveWindow.Metrics.DpiScale:F2}");
}

double elapsedMs = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
Console.WriteLine($"DirectPixels AOT smoke passed in {elapsedMs:F2} ms | WaylandAvailable={wayland.IsAvailable}");
return 0;
