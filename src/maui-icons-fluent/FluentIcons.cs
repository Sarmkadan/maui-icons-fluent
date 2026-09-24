namespace MauiIcons.Fluent;

/// <summary>
/// Entry point to the icon catalogue. The source generator emits a partial of this class
/// with one static property per icon (e.g. <c>FluentIcons.Home</c>, <c>FluentIcons.HomeFilled</c>).
/// </summary>
public static partial class FluentIcons
{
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
        => throw new NotImplementedException();

    /// <summary>
    /// Tries to look up an icon by its canonical name, style and size.
    /// </summary>
    /// <returns><see langword="true"/> when a matching icon exists.</returns>
    public static bool TryGet(string name, FluentIconStyle style, int size, out FluentIcon? icon)
        => throw new NotImplementedException();

    /// <summary>Enumerates every icon in the catalogue.</summary>
    public static IEnumerable<FluentIcon> All() => throw new NotImplementedException();

    /// <summary>Enumerates the distinct canonical icon names in the catalogue.</summary>
    public static IEnumerable<string> Names() => throw new NotImplementedException();
}
