using Internal = MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent;

/// <summary>
/// Public registry for adding icons to the <c>FluentIcons</c> catalogue at runtime, e.g. custom icons alongside the built-in set.
/// </summary>
public static class FluentIconRegistry
{
    /// <summary>
    /// Registers an icon into the catalogue, so that <c>FluentIcons.Get</c> and related lookups can find it.
    /// A later registration with the same name, style and size replaces the earlier one.
    /// </summary>
    /// <param name="icon">The icon to register. Must not be null.</param>
    public static void Register(FluentIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);

        Internal.FluentIconRegistry.Register(icon);
    }

    /// <summary>
    /// Tries to retrieve a registered icon by canonical name, style and size. Unlike <c>FluentIcons.TryGet</c>,
    /// there is no fallback: only an icon registered at exactly <paramref name="size"/> is returned.
    /// </summary>
    /// <param name="name">Canonical icon name. Matched case-insensitively.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size. Matched exactly.</param>
    /// <param name="icon">The matching icon, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when an icon with exactly this name, style and size is registered.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="style"/> is not a defined <see cref="FluentIconStyle"/> value.</exception>
    public static bool TryGet(string name, FluentIconStyle style, int size, out FluentIcon? icon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(style))
        {
            throw new ArgumentOutOfRangeException(nameof(style), style, $"Undefined {nameof(FluentIconStyle)} value: {style}.");
        }

        return Internal.FluentIconRegistry.TryGet(name, style, size, out icon);
    }

    /// <summary>
    /// Returns the available design sizes for a given icon name and style.
    /// </summary>
    /// <param name="name">Canonical icon name. Matched case-insensitively.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <returns>The registered sizes, sorted ascending. Empty when nothing is registered for the name and style.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="style"/> is not a defined <see cref="FluentIconStyle"/> value.</exception>
    public static IReadOnlyList<int> SizesFor(string name, FluentIconStyle style = FluentIconStyle.Regular)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(style))
        {
            throw new ArgumentOutOfRangeException(nameof(style), style, $"Undefined {nameof(FluentIconStyle)} value: {style}.");
        }

        return Internal.FluentIconRegistry.SizesFor(name, style).ToArray();
    }
}
