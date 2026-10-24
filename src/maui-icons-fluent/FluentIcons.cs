using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent;

/// <summary>
/// Entry point to the icon catalogue. The source generator emits a partial of this class
/// with one static property per icon (e.g. <c>FluentIcons.Home</c>, <c>FluentIcons.HomeFilled</c>).
/// </summary>
public static partial class FluentIcons
{
    /// <summary>Design size that <c>size: 0</c> resolves to. Fluent icons are drawn on a 24-unit grid.</summary>
    private const int DefaultSize = 24;

    /// <summary>Total number of icons available in this build of the package.</summary>
    public static int Count => throw new NotImplementedException();

    /// <summary>
    /// Looks up an icon by its canonical name, style and size.
    /// </summary>
    /// <param name="name">Canonical name, e.g. <c>Home</c>. Case-insensitive.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size. When 0, the closest available size to 24 is chosen.</param>
    /// <returns>The icon.</returns>
    /// <exception cref="KeyNotFoundException">No icon matches the given name/style/size.</exception>
    public static FluentIcon Get(string name, FluentIconStyle style = FluentIconStyle.Regular, int size = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateStyle(style, nameof(style));
        ArgumentOutOfRangeException.ThrowIfNegative(size, nameof(size));

        var icon = Resolve(name, style, size);
        if (icon is not null)
        {
            return icon;
        }

        var sizes = FluentIconRegistry.SizesFor(name, style).ToArray();
        var message = $"Icon '{name}' ({style}, {size}) not found.";
        if (sizes.Length > 0)
        {
            message += $" Available sizes: {string.Join(", ", sizes)}";
        }

        throw new KeyNotFoundException(message);
    }

    /// <summary>
    /// Tries to look up an icon by its canonical name, style and size.
    /// </summary>
    /// <returns><see langword="true"/> when a matching icon exists.</returns>
    public static bool TryGet(string name, FluentIconStyle style, int size, out FluentIcon? icon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateStyle(style, nameof(style));
        ArgumentOutOfRangeException.ThrowIfNegative(size, nameof(size));

        icon = Resolve(name, style, size);
        return icon is not null;
    }

    /// <summary>Enumerates every icon in the catalogue.</summary>
    public static IEnumerable<FluentIcon> All() => throw new NotImplementedException();

    /// <summary>Enumerates the distinct canonical icon names in the catalogue.</summary>
    public static IEnumerable<string> Names() => throw new NotImplementedException();

    /// <summary>
    /// Returns the available design sizes for a given icon name and style.
    /// </summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <returns>The available sizes, sorted ascending.</returns>
    public static IReadOnlyList<int> SizesOf(string name, FluentIconStyle style = FluentIconStyle.Regular)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateStyle(style, nameof(style));

        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns a copy of the icon rendered in a different style.
    /// </summary>
    /// <param name="icon">The source icon.</param>
    /// <param name="style">The desired style.</param>
    /// <returns>The icon in the requested style.</returns>
    public static FluentIcon WithStyle(FluentIcon icon, FluentIconStyle style)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ValidateStyle(style, nameof(style));

        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns a copy of the icon at a different design size.
    /// </summary>
    /// <param name="icon">The source icon.</param>
    /// <param name="size">The desired size. Must be greater than 0.</param>
    /// <returns>The icon at the requested size.</returns>
    public static FluentIcon WithSize(FluentIcon icon, int size)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size, nameof(size));

        throw new NotImplementedException();
    }

    /// <summary>
    /// Resolves an icon by name, style and size. A size of 0 means 24. When the exact size is not registered,
    /// the closest registered size for the name and style is used.
    /// </summary>
    private static FluentIcon? Resolve(string name, FluentIconStyle style, int size)
    {
        var target = size == 0 ? DefaultSize : size;
        if (FluentIconRegistry.TryGet(name, style, target, out var exact))
        {
            return exact;
        }

        var closest = ClosestSize(FluentIconRegistry.SizesFor(name, style), target);
        if (closest is null)
        {
            return null;
        }

        return FluentIconRegistry.TryGet(name, style, closest.Value, out var fallback) ? fallback : null;
    }

    /// <summary>
    /// Picks the size nearest to <paramref name="target"/>. On a tie the larger size wins.
    /// </summary>
    /// <returns>The chosen size, or <see langword="null"/> when <paramref name="sizes"/> is empty.</returns>
    private static int? ClosestSize(IEnumerable<int> sizes, int target)
    {
        int? best = null;
        foreach (var size in sizes)
        {
            if (best is null)
            {
                best = size;
                continue;
            }

            var distance = Math.Abs(size - target);
            var bestDistance = Math.Abs(best.Value - target);
            if (distance < bestDistance || (distance == bestDistance && size > best.Value))
            {
                best = size;
            }
        }

        return best;
    }

    /// <summary>
    /// Validates that <paramref name="style"/> is a defined <see cref="FluentIconStyle"/> value.
    /// </summary>
    private static void ValidateStyle(FluentIconStyle style, string paramName)
    {
        if (!Enum.IsDefined(style))
        {
            throw new ArgumentOutOfRangeException(paramName, style, $"Undefined {nameof(FluentIconStyle)} value: {style}.");
        }
    }
}
