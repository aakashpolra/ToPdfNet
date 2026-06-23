# Release

Releases are built from a clean `main` branch.

1. Update package notes and samples if behavior changed.
2. Run `dotnet restore`, `dotnet build`, and `dotnet test`.
3. Run `dotnet pack src/ToPdfNet/ToPdfNet.csproj -c Release`.
4. Run `dotnet pack src/ToPdfNet.Cli/ToPdfNet.Cli.csproj -c Release`.
5. Create a NuGet Trusted Publishing policy that matches `.github/workflows/release.yml`.
6. Create a GitHub Actions environment named `release`.
7. Create and push a `v*` tag, for example `v1.0.0`.
8. The release workflow publishes packages through NuGet Trusted Publishing. It
   does not use a long-lived NuGet API key secret.

The workflow also supports manual dispatch with a version string for maintainers
who prefer to publish from the GitHub Actions UI.
