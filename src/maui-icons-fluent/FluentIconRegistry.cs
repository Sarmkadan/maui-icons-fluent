namespace MauiIcons.Fluent;

/// <summary>
/// Internal mutable registry used by the source generator to populate the catalogue at module init.
/// </summary>
public static class FluentIconRegistry
{
    /// <summary>
    /// Registers an icon into the catalogue. Called by generated module initializers.
    /// </summary>
    /// <param name="icon">The icon to register. Must not be null.</param>
    public static void Register(FluentIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);

        throw new NotImplementedException();
    }

    /// <summary>
    /// Tries to retrieve a registered icon by canonical name, style and size.
    /// </summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size.</param>
    /// <param name="icon">The matching icon, or null.</param>
    /// <returns><see langword="true"/> when found.</returns>
    public static bool TryGet(string name, FluentIconStyle style, int size, out FluentIcon? icon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns the available design sizes for a given icon name and style.
    /// </summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <returns>The available sizes, sorted ascending.</returns>
    public static IReadOnlyList<int> SizesFor(string name, FluentIconStyle style = FluentIconStyle.Regular)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        throw new NotImplementedException();
    }
}
