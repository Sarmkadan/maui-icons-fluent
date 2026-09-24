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
| `FluentIcons` | Static catalogue: `Get`, `TryGet`, `All`, `Names`, plus one generated property per icon |
| `FluentIcon` | Immutable icon: `Name`, `Style`, `Size`, `PathData`, `ToSvgPath()` |
| `FluentIconStyle` | `Regular` or `Filled` |
| `FluentIconOptions` | Defaults (style, size, color), cache capacity, renderer override |
| `IFluentIconRenderer` | Platform renderer contract; `RenderAsync(icon, request)` returns an encoded PNG stream |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT - see [LICENSE](LICENSE). Fluent UI System Icons are (c) Microsoft, licensed under MIT.
