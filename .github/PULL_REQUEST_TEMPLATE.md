## Summary

Describe what this pull request changes and why.

## Verification

- [ ] `dotnet build DirectPixels.slnx -c Release`
- [ ] `dotnet test tests/DirectPixels.Tests/DirectPixels.Tests.csproj -c Release --no-build`
- [ ] `dotnet publish smoke/DirectPixels.Smoke.Aot/DirectPixels.Smoke.Aot.csproj -c Release -r linux-x64`
- [ ] `dotnet pack DirectPixels.slnx -c Release --no-build -o artifacts/packages`
