# Changelog

All notable changes to DirectPixels are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-12-27

### Added

- `DirectPixels.Abstractions`: OS-agnostic contracts for windowing (`IWindowFactory`, `IWindow`, `IWindowChrome`, `IWindowEventSource`, `IClipboard`, `IWindowHitTestClassifier`), input (`WindowEvent`, `WindowKey`, `PointerButton`, `PointerCursor`), and 2D pixel surfaces (`IPixelCanvas`, `IPixelImageStore`, `PixelColor`, `PixelRect`, `PixelClipScope`).
- `DirectPixels.Raster`: Zero-dependency SIMD (`Vector256` and `Vector128`) BGRA8888 2D software compositor (`RasterCanvasFactory`, `IRasterCanvas`), RGBA image and tinted-mask blitters with mirroring and bilinear scaling, raw BGRA span blitter, minimal damage-rect tracking, and deterministic headless `OffscreenWindowFactory`.
- `DirectPixels.Wayland`: Direct Linux Wayland host (`WaylandWindowFactory`) supporting `libwayland-client`, multi-buffered `wl_shm` with `wl_surface.frame` VSync pacing, `xdg-shell`, `zxdg_decoration_manager_v1`, `wp_fractional_scale_v1`, `wp_viewporter`, `wp_cursor_shape_v1`, `xdg_activation_v1`, `libxkbcommon`, `wl_data_device` clipboard and drag-and-drop, and borderless custom window chrome hit-testing.
- Native AOT smoke suite (`smoke/DirectPixels.Smoke.Aot`), minimal sample (`samples/DirectPixels.Samples.Minimal`), BenchmarkDotNet 1080p raster suite (`benchmarks/DirectPixels.Benchmarks`), and xUnit test suite (`tests/DirectPixels.Tests`).
