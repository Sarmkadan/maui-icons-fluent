# maui-icons-fluent

[![CI](https://github.com/Sarmkadan/maui-icons-fluent/actions/workflows/ci.yml/badge.svg)](https://github.com/Sarmkadan/maui-icons-fluent/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/maui-icons-fluent.svg)](https://www.nuget.org/packages/maui-icons-fluent)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

Fluent UI icon pack for .NET MAUI as source-generated C# - no fonts or SVG at runtime.

The whole [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) catalogue is compiled into
strongly-typed C# at build time. Your app ships only the icons it references, as compact path data, and renders them
natively on each platform. No icon font to register, no SVG parser in the binary, no runtime file I/O.

## Features

- Strongly-typed access: `FluentIcons.Home`, `FluentIcons.HomeFilled` - autocomplete and compile-time checking
- Regular and Filled styles, all design sizes (16/20/24/28/32/48)
- Zero runtime parsing: geometry is pre-compiled to a compact binary format by a source generator
- Trimming and AOT friendly: unreferenced icons are dropped by the linker
- Pluggable renderer per platform (`IFluentIconRenderer`) with an in-memory bitmap cache
- Works on Android, iOS, MacCatalyst and Windows

## Quick start

```csharp
using MauiIcons.Fluent;

// MauiProgram.cs
builder.UseFluentIcons(options =>
{
    options.DefaultSize = 24;
    options.DefaultColor = 0xFF1F1F1F;
});
```

```csharp
// Anywhere in your app
FluentIcon icon = FluentIcons.Get("Home", FluentIconStyle.Filled, size: 24);

// or via generated members (after the generator runs)
// FluentIcon icon = FluentIcons.HomeFilled;
```

```xml
<!-- XAML -->
<Image Source="{fluent:Icon Home, Style=Filled, Size=24, Color=#1F1F1F}" />
```

## Installation

```bash
dotnet add package maui-icons-fluent
```

Requires .NET 9 and .NET MAUI.

## API overview

| Type | Purpose |
| --- | --- |
| `FluentIcons` | Static catalogue: `Get`, `TryGet`, `All`, `Names`, `Count`, `WithStyle`, `WithSize`, `SizesOf`, plus one generated property per icon |
| `FluentIcon` | Immutable icon: `Name`, `Style`, `Size`, `PathData`, `ToSvgPath()`, `GetCommands()` |
| `FluentIconStyle` | `Regular` (outlined) or `Filled` |
| `FluentIconSizes` | Valid design sizes in `All` (16, 20, 24, 28, 32, 48) and `IsValid(size)` |
| `FluentIconOptions` | Defaults (`DefaultStyle`, `DefaultSize`, `DefaultColor`), `CacheCapacity`, `Renderer` override |
| `IFluentIconRenderer` / `FluentIconRenderRequest` | Platform renderer contract; `RenderAsync(icon, request)` returns an encoded PNG stream. The request is `(Size, Color, Scale)`, with color packed as `0xAARRGGBB` |

## Looking up icons

Icons are registered by the generated module initializer. Until the generated output is part of your build,
`FluentIcons.Count` is `0` and every lookup throws `KeyNotFoundException`.

`Get` takes the canonical name (case-insensitive), a style and a size. Style defaults to `Regular` and size defaults to `0`,
which means 24.

```csharp
using MauiIcons.Fluent;

// Regular style, size 24
FluentIcon home = FluentIcons.Get("Home");

// Explicit style and size
FluentIcon filledHome = FluentIcons.Get("Home", FluentIconStyle.Filled, 20);
```

`TryGet` has no default arguments, so pass all three values. It returns `false` instead of throwing:

```csharp
if (FluentIcons.TryGet("Home", FluentIconStyle.Filled, 24, out var icon) && icon is not null)
{
    Console.WriteLine(icon); // "Home (Filled, 24)"
}
```

### Closest-size fallback

When the requested size is not registered for that name and style, the closest registered size is used. This applies to
both `Get` and `TryGet`:

- Size `0` is treated as `24` first, then resolved as usual.
- A size that does not exist resolves to the closest available size. On a tie, the larger size wins.
- The fallback stays within one name and style. If nothing is registered for that name and style, `Get` throws
  `KeyNotFoundException` and `TryGet` returns `false`.

```csharp
// Size 0 resolves to 24
FluentIcon a = FluentIcons.Get("Home", FluentIconStyle.Regular, 0);

// 22 is 2 away from both 20 and 24, so the larger size wins: 24
FluentIcon b = FluentIcons.Get("Home", FluentIconStyle.Regular, 22);

// Only Filled 24 is registered for Home, so any Filled size resolves to it
FluentIcon c = FluentIcons.Get("Home", FluentIconStyle.Filled, 16);
```

### Enumerating the catalogue

```csharp
using MauiIcons.Fluent;

int total = FluentIcons.Count;                        // distinct name/style/size combinations
IEnumerable<string> names = FluentIcons.Names();      // distinct names, sorted case-insensitively
IEnumerable<FluentIcon> everything = FluentIcons.All(); // ordered by name, then style, then size

IEnumerable<FluentIcon> filled = FluentIcons.WithStyle(FluentIconStyle.Filled);
IEnumerable<FluentIcon> at24 = FluentIcons.WithSize(24);

IReadOnlyList<int> regularSizes = FluentIcons.SizesOf("Home");                        // Regular by default
IReadOnlyList<int> filledSizes = FluentIcons.SizesOf("Home", FluentIconStyle.Filled); // ascending, empty if none
```

### Using icons with SVG-based controls

`ToSvgPath()` returns the icon geometry as an SVG path `d` string. The coordinates are in the icon's design units, so
the matching `viewBox` is `0 0 Size Size`. The result is cached, and an empty path gives an empty string.

```csharp
using MauiIcons.Fluent;

FluentIcon icon = FluentIcons.Get("Home", FluentIconStyle.Filled, 24);

string d = icon.ToSvgPath();
string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {icon.Size} {icon.Size}\"><path d=\"{d}\" /></svg>";
```

## Icon naming

Each generated property is named from the icon's name, style and size:

- The name keeps only ASCII letters and digits, and its first character is upper-cased. Other words are not re-capitalised,
  so `add circle` becomes `Addcircle`.
- A leading digit gets a `_` prefix, so `3dRotate` becomes `_3dRotate`.
- `Filled` is appended for the `Filled` style.
- The size is appended unless it is 24.

| Name | Style | Size | Member |
| --- | --- | --- | --- |
| `Home` | Regular | 24 | `FluentIcons.Home` |
| `Home` | Filled | 24 | `FluentIcons.HomeFilled` |
| `Home` | Regular | 16 | `FluentIcons.Home16` |
| `Home` | Filled | 48 | `FluentIcons.HomeFilled48` |

Each property returns the same icon as `Get` with the matching name, style and size. The naming rules are implemented by
`FluentIconCodeEmitter.ToMemberName`, which is internal to the generator.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT - see [LICENSE](LICENSE). Fluent UI System Icons are (c) Microsoft, licensed under MIT.
