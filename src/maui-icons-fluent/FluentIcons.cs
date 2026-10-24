using MauiIcons.Fluent.Internal;
using Registry = MauiIcons.Fluent.Internal.FluentIconRegistry;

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
    public static int Count => Registry.Count;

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

        var sizes = Registry.SizesFor(name, style).ToArray();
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

    /// <summary>
    /// Returns a snapshot of every icon in the catalogue, ordered by name (case-insensitive), then style, then size.
    /// </summary>
    public static IEnumerable<FluentIcon> All() => Snapshot();

    /// <summary>
    /// Returns the distinct canonical icon names in the catalogue, ordered ascending (case-insensitive).
    /// Each name keeps the casing of the first icon registered under it.
    /// </summary>
    public static IEnumerable<string> Names()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        foreach (var icon in Registry.Icons)
        {
            if (seen.Add(icon.Name))
            {
                names.Add(icon.Name);
            }
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        return names;
    }

    /// <summary>
    /// Returns a snapshot of the icons in the given style, in the same order as <see cref="All"/>.
    /// </summary>
    /// <param name="style">Regular or Filled.</param>
    public static IEnumerable<FluentIcon> WithStyle(FluentIconStyle style)
    {
        ValidateStyle(style, nameof(style));

        return Snapshot().Where(i => i.Style == style).ToArray();
    }

    /// <summary>
    /// Returns a snapshot of the icons at the given design size, in the same order as <see cref="All"/>.
    /// </summary>
    /// <param name="size">Design size. Must be greater than 0.</param>
    public static IEnumerable<FluentIcon> WithSize(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size, nameof(size));

        return Snapshot().Where(i => i.Size == size).ToArray();
    }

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

        return Registry.SizesFor(name, style).ToArray();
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
        if (Registry.TryGet(name, style, target, out var exact))
        {
            return exact;
        }

        var closest = ClosestSize(Registry.SizesFor(name, style), target);
        if (closest is null)
        {
            return null;
        }

        return Registry.TryGet(name, style, closest.Value, out var fallback) ? fallback : null;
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
    /// Materialises the registry into an array ordered by name (case-insensitive), style, then size.
    /// </summary>
    private static FluentIcon[] Snapshot() =>
        Registry.Icons
            .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i.Style)
            .ThenBy(i => i.Size)
            .ToArray();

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
