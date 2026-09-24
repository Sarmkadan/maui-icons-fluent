# maui-icons-fluent

Fluent UI icon pack for .NET MAUI as source-generated C#. No fonts or SVG parsing at runtime.

## Build

```bash
dotnet restore
dotnet build -c Release
dotnet pack src/maui-icons-fluent -c Release -o artifacts
```

## Test

```bash
dotnet test
dotnet test --filter "FullyQualifiedName~PlaceholderTests"
```

The test project sets `RollForward=Major`, so tests run on a newer installed runtime when net9.0 is absent.

## Architecture

- `MauiIcons.Fluent.FluentIcons` - static catalogue. A source generator (planned: `src/maui-icons-fluent.Generator`)
  emits a partial of this class with one property per icon and populates the lookup tables used by `Get`/`TryGet`.
- `FluentIcon` - immutable icon record: name, style, design size, pre-compiled `PathData` (compact binary format).
- `IFluentIconRenderer` - platform contract that turns `PathData` into an encoded bitmap. One implementation per
  MAUI platform; `FluentIconOptions.Renderer` overrides it.
- `FluentIconOptions` - defaults and cache settings, registered through `MauiAppBuilder.UseFluentIcons(...)`.

Data flow: fluentui-system-icons SVG (build time) -> generator -> `PathData` bytes in the assembly -> renderer -> PNG stream -> `ImageSource`.

## Key directories

- `src/maui-icons-fluent/` - runtime library (package `maui-icons-fluent`, namespace `MauiIcons.Fluent`)
- `tests/maui-icons-fluent.Tests/` - xunit tests
- `.github/workflows/ci.yml` - build + test on push/PR

## Conventions

- `Directory.Build.props` enforces `Nullable`, `LangVersion=latest`, `TreatWarningsAsErrors`.
- Every public member has XML docs (`GenerateDocumentationFile=true`, missing docs fail the build).
- Colors are packed `uint` in `0xAARRGGBB`; sizes are device-independent units.
- Stubs that are not yet implemented throw `NotImplementedException` - replace, do not wrap.
- Do not add Co-Authored-By trailers to commits.
