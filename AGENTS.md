# DirectPixels Agent and Contributor Guide

This guide defines the architecture, encapsulation rules, documentation gates, and verification workflow for contributors and coding agents working in `DirectPixels`.

## Stack and Compiler Gates

- Runtime and SDK: `.NET 11` (`net11.0`), `LangVersion=latest`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `IsAotCompatible=true`, `EnableTrimAnalyzer=true`.
- XML documentation: `GenerateDocumentationFile=true` with `CS1591` and `StyleCop.Analyzers` (`SA1600-SA1629`, excluding file headers and robotic boilerplate rules `SA1623`/`SA1624`/`SA1642`/`SA1643`). Write practical, accurate XML comments explaining contracts, coordinate spaces, and edge cases.
- Zero runtime NuGet dependencies across all `src/` packages (`StyleCop.Analyzers` is `PrivateAssets=all`).
- Zero `InternalsVisibleTo` anywhere in the solution; backends compose `DirectPixels.Raster` strictly through `IRasterCanvas` and `RasterCanvasFactory`, and tests run exclusively through public contracts.

## Project Boundaries

Dependencies point strictly inward:

1. `src/DirectPixels.Abstractions/`: Zero project or NuGet dependencies. Holds only external-facing contracts (`Pixels/`, `Windowing/`, `Input/`), value objects (`readonly record struct`), options (`sealed class` with `required`/`init`), and the closed `WindowEvent` union. Never introduce OS-specific types or concepts.
2. `src/DirectPixels.Raster/`: References only `DirectPixels.Abstractions`. Holds the cross-platform SIMD BGRA8888 compositor, `IRasterCanvas`, `RasterCanvasFactory`, and headless `OffscreenWindowFactory`. All blitters, image tables, and offscreen implementations stay `internal sealed`.
3. `src/DirectPixels.Wayland/`: References only `DirectPixels.Abstractions` and `DirectPixels.Raster`. Only `WaylandWindowFactory` is `public`. All `libwayland-client`, `libxkbcommon`, `libwayland-cursor`, and `libc` interop, protocol tables, shell controllers, input handlers, and data-device clipboard/drag-and-drop types stay `internal sealed`.

## Coding Rules

- Keep every folder at 10 `.cs` files or fewer, one top-level type per file (nested closed-union cases live in the union file), and file-scoped namespaces mirroring folder paths.
- Use `readonly record struct` for small immutable value objects (`PixelColor`, `PixelPoint`, `PixelSize`, `PixelRect`, `PixelImageId`, `WindowMetrics`) and explicit `sealed class` declarations with `required`/`init` properties for options.
- No primary constructors on `class` types, no `!` null-forgiving operators, no `new object()` locks (use `System.Threading.Lock`), and no vague folder names (`Common`, `Shared`, `Utils`, `Helpers`, `Core`, `Managers`).
- Use `NativeLibrary.TryLoad` for optional runtime native libraries (`libwayland-client.so.0`, `libwayland-cursor.so.0`, `libxkbcommon.so.0`) so `IsAvailable` probes never throw and binaries do not hard-fail on systems lacking Wayland.

## Verification

Run Release build, xUnit tests, Native AOT smoke publish/execution, and NuGet pack verification before committing:

```bash
dotnet build DirectPixels.slnx -c Release
dotnet test tests/DirectPixels.Tests/DirectPixels.Tests.csproj -c Release --no-build
dotnet publish smoke/DirectPixels.Smoke.Aot/DirectPixels.Smoke.Aot.csproj -c Release -r linux-x64
./smoke/DirectPixels.Smoke.Aot/bin/Release/net11.0/linux-x64/publish/DirectPixels.Smoke.Aot --wayland
```
