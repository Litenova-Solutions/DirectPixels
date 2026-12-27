<div align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/Litenova-Solutions/DirectPixels/main/assets/logo/png/lockup-on-dark-480h.png">
    <source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/Litenova-Solutions/DirectPixels/main/assets/logo/png/lockup-on-light-480h.png">
    <img src="https://raw.githubusercontent.com/Litenova-Solutions/DirectPixels/main/assets/logo/png/lockup-on-light-480h.png" alt="DirectPixels" height="72">
  </picture>

  <p><strong>Sub-millisecond, zero-dependency Native AOT windowing and SIMD 2D pixel surface for .NET 11.</strong></p>

  <p>
    <a href="https://www.nuget.org/packages/DirectPixels.Abstractions"><img src="https://img.shields.io/nuget/v/DirectPixels.Abstractions?color=EFA73A&labelColor=0F1B33&label=NuGet" alt="NuGet"></a>
    <a href="https://www.nuget.org/packages/DirectPixels.Abstractions"><img src="https://img.shields.io/nuget/dt/DirectPixels.Abstractions?color=EFA73A&labelColor=0F1B33&label=Downloads" alt="NuGet Downloads"></a>
    <a href="https://github.com/Litenova-Solutions/DirectPixels/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/Litenova-Solutions/DirectPixels/ci.yml?branch=main&label=CI&labelColor=0F1B33" alt="CI"></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-0F1B33.svg" alt="License: MIT"></a>
    <a href="#building"><img src="https://img.shields.io/badge/.NET%2011-Native%20AOT-EFA73A.svg?labelColor=0F1B33" alt=".NET 11 Native AOT"></a>
  </p>

  <p>
    <a href="#features">Features</a> &middot;
    <a href="#performance">Performance</a> &middot;
    <a href="#installation">Installation</a> &middot;
    <a href="#quick-start">Quick Start</a> &middot;
    <a href="#architecture">Architecture</a> &middot;
    <a href="#building">Building</a>
  </p>
</div>

<br>

Built for latency-sensitive native desktop tools, editors, and utilities that want `0.70 ms` 1080p frames, `0 B` per-frame allocations, and a `1.31 MiB` standalone binary without Electron, GTK, Qt, Avalonia, SDL, or OpenGL overhead. DirectPixels talks directly to native OS display servers and composites BGRA8888 pixel surfaces in managed SIMD code.

## Features

- **Zero runtime dependencies and 100% Native AOT:** Zero third-party runtime NuGet packages, zero reflection, and full trim/AOT analyzer verification across all libraries.
- **SIMD 2D software compositor:** Hardware-accelerated `Vector256` and `Vector128` BGRA8888 solid fills, straight-alpha blending, nested clip stacks, RGBA image and tinted-mask blitting with mirroring/bilinear scaling, raw BGRA span blitting, and minimal damage-rect tracking.
- **Direct Linux Wayland backend:** Speaks `libwayland-client`, `wl_shm` multi-buffering, `xdg-shell`, `zxdg_decoration_manager_v1`, `wp_fractional_scale_v1`, `wp_viewporter`, `wp_cursor_shape_v1`, `xdg_activation_v1`, `libxkbcommon`, and `wl_data_device` clipboard and drag-and-drop with borderless custom chrome support.
- **Deterministic headless offscreen surface:** Ships an offscreen `IWindow` implementation backed by the exact same SIMD rasterizer for unit tests, CI visual regression dumps, and headless rendering.

## Performance

Measured on Linux (`Ubuntu 26.04.1 LTS`, `AMD Ryzen Threadripper PRO 5955WX`, `.NET 11.0.1`, `x86-64-v3`).

### Native AOT Footprint and Cold Startup (`DirectPixels.Smoke.Aot`, `linux-x64`)

| Metric | Measured |
| --- | --- |
| Stripped Native AOT binary size | `1.31 MiB` (`1,376,264` bytes) |
| Link-time ELF shared libraries (`ldd`) | `libc.so.6`, `libm.so.6` only |
| Cold headless offscreen first frame | `0.35 ms` median (`0.31-0.38 ms`) |
| Cold live Wayland first frame (`720x480` physical at `1.50x` scale) | `3.26-5.84 ms` |

### 1080p SIMD 2D Composition (`BenchmarkDotNet v0.16.0-preview.2`, `[MemoryDiagnoser]`)

| Benchmark (`1920x1080` BGRA8888, `8.29 MB` frame) | Mean | Error | Allocated |
| --- | ---: | ---: | ---: |
| `Clear 1080p (SIMD)` | `90.18 us` | `0.15 us` | `0 B` |
| `FillRect Opaque 1080p (SIMD)` | `94.30 us` | `0.08 us` | `0 B` |
| `FillRect Alpha-Blend 1080p (SIMD)` | `614.76 us` | `0.27 us` | `0 B` |
| `BlitTintedMask 500 Glyphs (12x16)` | `509.26 us` | `1.01 us` | `0 B` |
| `BlitImage Bilinear 720p to 1080p` | `1,617.75 us` | `13.43 us` | `8,722 B` |
| `Composite Full 1080p Desktop Frame` | `703.69 us` | `1.31 us` | `0 B` |

A full `1080p` desktop workbench frame (backdrop clear, top bar, sidebar, table, 20 rows, progress bars, inspector panel, and 500 anti-aliased glyph blits) composes in `0.70 ms` with zero managed allocations, well inside both `16.6 ms` (60 Hz) and `8.3 ms` (120 Hz) frame budgets.

Reproduce locally:

```bash
dotnet run --project benchmarks/DirectPixels.Benchmarks/DirectPixels.Benchmarks.csproj -c Release -- --filter "*"
```

## Installation

Choose the package that matches your target project:

| Package | NuGet | Install When Building | Includes Transitively |
| --- | --- | --- | --- |
| [`DirectPixels.Wayland`](https://www.nuget.org/packages/DirectPixels.Wayland) | [![NuGet](https://img.shields.io/nuget/v/DirectPixels.Wayland?color=EFA73A&labelColor=0F1B33&label=NuGet)](https://www.nuget.org/packages/DirectPixels.Wayland) | Linux Wayland desktop apps (`WaylandWindowFactory`: `wl_shm`, `xdg-shell`, fractional DPI, keyboard/pointer input, clipboard, drag-and-drop) | `DirectPixels.Raster`, `DirectPixels.Abstractions` |
| [`DirectPixels.Raster`](https://www.nuget.org/packages/DirectPixels.Raster) | [![NuGet](https://img.shields.io/nuget/v/DirectPixels.Raster?color=EFA73A&labelColor=0F1B33&label=NuGet)](https://www.nuget.org/packages/DirectPixels.Raster) | Headless/offscreen rendering, image export, or CI visual tests (`RasterCanvasFactory`, `OffscreenWindowFactory`, `IRasterCanvas`) | `DirectPixels.Abstractions` |
| [`DirectPixels.Abstractions`](https://www.nuget.org/packages/DirectPixels.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/DirectPixels.Abstractions?color=EFA73A&labelColor=0F1B33&label=NuGet)](https://www.nuget.org/packages/DirectPixels.Abstractions) | OS-agnostic UI or rendering libraries that only need contracts (`IWindowFactory`, `IWindow`, `IPixelCanvas`, `WindowEvent`) | None |

Linux Wayland desktop app:

```bash
dotnet add package DirectPixels.Wayland
```

Headless / offscreen rendering only:

```bash
dotnet add package DirectPixels.Raster
```

Shared OS-agnostic UI or rendering library:

```bash
dotnet add package DirectPixels.Abstractions
```

On Linux, native runtime libraries (`libwayland-client.so.0`, `libxkbcommon.so.0`, `libwayland-cursor.so.0`) are probed dynamically at runtime via `NativeLibrary.TryLoad` with zero link-time ELF coupling.

Planned `0.x` backends sharing `DirectPixels.Abstractions` and `DirectPixels.Raster`: `DirectPixels.Windows` (`0.2.0`, Win32 `CreateDIBSection` / `BitBlt` / Per-Monitor DPI V2), `DirectPixels.MacOS` (`0.3.0`, AppKit `NSWindow` / `CALayer`), and optional `DirectPixels.Sdl2` for X11 fallback.

## Quick Start

```csharp
using DirectPixels.Abstractions.Input;
using DirectPixels.Abstractions.Pixels;
using DirectPixels.Abstractions.Windowing;
using DirectPixels.Raster;
using DirectPixels.Wayland;

IWindowFactory wayland = WaylandWindowFactory.CreateDefault();
IWindowFactory factory = wayland.IsAvailable ? wayland : OffscreenWindowFactory.CreateDefault();

using IWindow window = factory.CreateWindow(new WindowOptions
{
    Title = "DirectPixels Demo",
    AppId = "solutions.litenova.directpixels.demo",
    LogicalWidth = 800,
    LogicalHeight = 480,
});

bool running = true;
while (running)
{
    while (window.Events.TryPoll(out WindowEvent? ev))
    {
        if (ev is WindowEvent.CloseRequested or WindowEvent.KeyDown { Key: WindowKey.Escape })
        {
            running = false;
        }
    }

    if (!window.IsFramePending)
    {
        window.PrepareFrame();
        window.Canvas.Clear(new PixelColor(8, 17, 33));
        using (window.Canvas.PushClip(new PixelRect(24, 24, 240, 120)))
        {
            window.Canvas.FillRect(0, 0, 800, 480, new PixelColor(239, 167, 58));
        }

        window.Present();
    }

    _ = window.Events.Wait(timeoutMilliseconds: 100, out _);
}
```

## Architecture

Dependencies point strictly inward (`DirectPixels.Wayland` -> `DirectPixels.Raster` -> `DirectPixels.Abstractions`), with zero `InternalsVisibleTo` anywhere in the solution. Every implementation assembly exposes only its public factory entry point; all blitters, protocol tables, and OS interop types stay `internal sealed`. See [AGENTS.md](AGENTS.md) and [CONTRIBUTING.md](CONTRIBUTING.md) for engineering rules and contribution guidelines.

## Building

Prerequisites: `.NET 11` SDK (`dotnet --version`), plus `clang` or `gcc` and `zlib1g-dev` on Linux for Native AOT publishing.

```bash
dotnet build DirectPixels.slnx -c Release
dotnet test tests/DirectPixels.Tests/DirectPixels.Tests.csproj -c Release --no-build
dotnet publish smoke/DirectPixels.Smoke.Aot/DirectPixels.Smoke.Aot.csproj -c Release -r linux-x64
./smoke/DirectPixels.Smoke.Aot/bin/Release/net11.0/linux-x64/publish/DirectPixels.Smoke.Aot --wayland
dotnet pack DirectPixels.slnx -c Release --no-build -o artifacts/packages
```

## License

MIT. See [LICENSE](LICENSE).
