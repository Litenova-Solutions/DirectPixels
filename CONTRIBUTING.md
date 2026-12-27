# Contributing to DirectPixels

Thank you for your interest in contributing to DirectPixels.

## Engineering Rules

DirectPixels enforces strict architectural boundaries, Native AOT compatibility, and documentation gates:

- Zero runtime NuGet dependencies across all packages in `src/`.
- Zero `InternalsVisibleTo`: tests and backends interact strictly through public contracts and factories.
- `TreatWarningsAsErrors=true`, `IsAotCompatible=true`, `EnableTrimAnalyzer=true`, and XML documentation comments (`CS1591` + StyleCop) on all `src/` types and members.
- Keep `DirectPixels.Abstractions` and `DirectPixels.Raster` completely OS-agnostic.

See [AGENTS.md](AGENTS.md) for the complete contributor and architecture rules.

## Local Verification

Run the full verification sequence before opening a pull request:

```bash
dotnet build DirectPixels.slnx -c Release
dotnet test tests/DirectPixels.Tests/DirectPixels.Tests.csproj -c Release --no-build
dotnet publish smoke/DirectPixels.Smoke.Aot/DirectPixels.Smoke.Aot.csproj -c Release -r linux-x64
./smoke/DirectPixels.Smoke.Aot/bin/Release/net11.0/linux-x64/publish/DirectPixels.Smoke.Aot
dotnet pack DirectPixels.slnx -c Release --no-build -o artifacts/packages
```

## Pull Requests

- Keep changes focused on a single concern or bug fix.
- Add or update unit tests in `tests/DirectPixels.Tests/` for behavioral changes.
- Update `CHANGELOG.md` under `[Unreleased]` for user-visible changes.
