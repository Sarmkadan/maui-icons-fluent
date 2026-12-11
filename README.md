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
builder.Services.AddFluentIcons(options =>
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
- If the result equals a member already on `FluentIcons` (such as `Get`, `Count` or `Names`), `Icon` is appended, so `Get` becomes `GetIcon`.

| Name | Style | Size | Member |
| --- | --- | --- | --- |
| `Home` | Regular | 24 | `FluentIcons.Home` |
| `Get` | Regular | 24 | `FluentIcons.GetIcon` |
| `Home` | Filled | 24 | `FluentIcons.HomeFilled` |
| `Home` | Regular | 16 | `FluentIcons.Home16` |
| `Home` | Filled | 48 | `FluentIcons.HomeFilled48` |

Each property returns the same icon as `Get` with the matching name, style and size. The naming rules are implemented by
`FluentIconCodeEmitter.ToMemberName`, which is internal to the generator.

## Rendering

Rendering lives in `src/maui-icons-fluent/Rendering/`. `SoftwareFluentIconRenderer` is the default renderer when
`FluentIconOptions.Renderer` is `null`. It is a managed, platform-independent CPU renderer and needs no platform APIs.
It turns a `FluentIcon` and a `FluentIconRenderRequest(Size, Color, Scale)` into a PNG stream:

1. `FluentIcon.GetCommands()` decodes the path data into `PathCommand`s.
2. `PathFlattener.Flatten` turns curves into polygons, scaled from design units to pixels.
3. `ScanlineRasterizer.FillNonZero` produces an 8-bit coverage mask with the non-zero winding rule, the fill rule
   Fluent SVG icons use.
4. The colour is written as straight (non-premultiplied) RGBA. RGB is constant for the whole icon, and alpha is
   `A * coverage / 255`, where `A` is the top byte of `Color` (`0xAARRGGBB`).
5. `PngEncoder` writes the 8-bit RGBA image to a `MemoryStream`, which is rewound to position `0`.

The pixel size is `ceil(Size * Scale)` on each side. `Size: 24, Scale: 2` gives a 48x48 image, and `Size: 20, Scale: 1.5`
gives 30x30. `Size * Scale` may not exceed `FluentIconRenderRequest.MaxPixelSize` (4096). `Validate()` throws
`ArgumentOutOfRangeException` for a non-positive or non-finite `Size` or `Scale`, or for a result above that limit.

### Rendering to a file

```csharp
using MauiIcons.Fluent;
using MauiIcons.Fluent.Rendering;

var renderer = new SoftwareFluentIconRenderer();
FluentIcon icon = FluentIcons.Get("Home", FluentIconStyle.Filled, 24);
var request = new FluentIconRenderRequest(Size: 24, Color: 0xFF1F1F1F, Scale: 2); // 48x48 pixels

await using Stream image = await renderer.RenderAsync(icon, request);
using var bytes = new MemoryStream();
await image.CopyToAsync(bytes);
await File.WriteAllBytesAsync("home-filled-48.png", bytes.ToArray());
```

### Caching renders

`CachingFluentIconRenderer` wraps any `IFluentIconRenderer`. On a miss it calls the inner renderer and stores the encoded
PNG bytes. On a hit it returns a read-only stream over the cached bytes, so callers cannot change the cache. The key is the
icon's name, style and size, plus the request's `Size`, `Color` and `Scale`.

```csharp
using MauiIcons.Fluent;
using MauiIcons.Fluent.Rendering;

var cache = new FluentIconRenderCache(capacity: 256);
var renderer = new CachingFluentIconRenderer(new SoftwareFluentIconRenderer(), cache);

var request = new FluentIconRenderRequest(24, 0xFF1F1F1F, 2);
FluentIcon icon = FluentIcons.Get("Home", FluentIconStyle.Filled, 24);

await using (await renderer.RenderAsync(icon, request)) { } // miss: rendered and stored
await using (await renderer.RenderAsync(icon, request)) { } // hit: served from the cache

logger.LogInformation(
    "Icon cache: {Hits} hits, {Misses} misses, {Entries}/{Capacity} entries",
    cache.HitCount, cache.MissCount, cache.Count, cache.Capacity);
```

`HitCount` and `MissCount` are running totals read under the cache's lock, so they are safe to log from any thread. The
cache evicts the least recently used entry once `Count` would exceed `Capacity`. With `capacity: 0` caching is disabled,
and both counters stay at `0` because lookups are skipped entirely.

### Custom renderers

Implement `IFluentIconRenderer` to draw with a platform API instead of the software rasteriser. The returned stream must
hold an encoded image and be positioned at `0`.

```csharp
using MauiIcons.Fluent;

public sealed class PlatformFluentIconRenderer : IFluentIconRenderer
{
    public Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(icon);
        request.Validate();

        // Draw icon.GetCommands() at ceil(request.Size * request.Scale) pixels in request.Color,
        // then return the encoded image.
        throw new NotImplementedException();
    }
}
```

Register it through `FluentIconOptions.Renderer`. To cache its output as well, wrap it in `CachingFluentIconRenderer`:

```csharp
builder.Services.AddFluentIcons(options =>
{
    options.Renderer = new CachingFluentIconRenderer(new PlatformFluentIconRenderer(), options.CacheCapacity);
});
```

If `Renderer` is already a `CachingFluentIconRenderer` it is used as-is and `CacheCapacity` is ignored.

### Path data format

`FluentIconPathWriter` compiles an SVG path into the byte array stored in each `FluentIcon`. The layout is a version
header, then a sequence of opcodes with their operands, terminated by `End`:

| Element | Byte | Operands | Meaning |
| --- | --- | --- | --- |
| Header | `0x01` | none | Format version, `FluentIconPathWriter.Version`. Anything else is rejected |
| `End` | `0x00` | none | End of data. Missing `End` means the data is truncated |
| `MoveTo` | `0x01` | `x, y` | Start a new subpath |
| `LineTo` | `0x02` | `x, y` | Straight segment to `(x, y)` |
| `QuadTo` | `0x03` | `cx, cy, x, y` | Quadratic curve with control point `(cx, cy)` |
| `CubicTo` | `0x04` | `c1x, c1y, c2x, c2y, x, y` | Cubic curve with two control points |
| `Close` | `0x05` | none | Close the current subpath |

Each coordinate is a zigzag LEB128 varint of `(int)MathF.Round(value * 64)`. Coordinates therefore have a precision of
1/64 design unit. The varint uses 7 bits per byte and at most 5 bytes. For example, `1.5` is stored as `96`, zigzag
`192`, bytes `C0 01`. `-0.25` is stored as `-16`, zigzag `31`, byte `1F`.

For tooling, `FluentIconPathReader.Read` decodes the bytes back into `PathCommand`s, and `SvgPathParser.Parse` turns an
SVG `d` string into the same commands. Both live in `MauiIcons.Fluent.Internal`, which is not a stable API:

```csharp
using MauiIcons.Fluent.Internal;

byte[] data = new FluentIconPathWriter().MoveTo(0, 0).LineTo(24, 0).Close().ToArray();
IReadOnlyList<PathCommand> commands = FluentIconPathReader.Read(data);
List<PathCommand> parsed = SvgPathParser.Parse("M0 0H24Z");
```

### Build-time generation

`FluentIconCodeEmitter.Emit` turns `FluentIconDefinition` records (`Name`, `Style`, `Size`, `SvgPathData`) into the C#
source of a `public static partial class FluentIcons`. The example below emits two members, `FluentIcons.Home` and
`FluentIcons.HomeFilled`. The path data is illustrative:

```csharp
var home = new FluentIconDefinition("Home", FluentIconStyle.Regular, 24, "M3 10L12 3L21 10V21H3Z");
var filled = new FluentIconDefinition("Home", FluentIconStyle.Filled, 24, "M3 10L12 3L21 10V21H3Z");
// Generated members: FluentIcons.Home and FluentIcons.HomeFilled
string source = FluentIconCodeEmitter.Emit(new[] { home, filled });
File.WriteAllText("FluentIcons.g.cs", source);
```

For each definition, `Emit` parses the SVG path with `SvgPathParser`, encodes it with `FluentIconPathWriter`, and writes
a `FluentIcon` backed by a `byte[]` literal. It rejects an undefined style, and it throws `ArgumentException` when two
definitions map to the same member name. The output ends with a `[System.Runtime.CompilerServices.ModuleInitializer]`
method, `RegisterGenerated`. It calls `global::MauiIcons.Fluent.Internal.FluentIconRegistry.Register` for every icon, so
the lookup tables are filled when the assembly loads. The Roslyn source generator that calls `Emit` at build time is
planned and is not in this tree yet.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT - see [LICENSE](LICENSE). Fluent UI System Icons are (c) Microsoft, licensed under MIT.
