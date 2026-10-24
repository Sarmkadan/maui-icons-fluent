using System.ComponentModel;

namespace MauiIcons.Fluent.Internal;

/// <summary>
/// Lookup key of a registered icon. The name is normalised to lower-invariant so lookups are case-insensitive.
/// </summary>
internal readonly record struct FluentIconKey
{
    /// <summary>Creates a key and normalises <paramref name="name"/> to lower-invariant.</summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size.</param>
    public FluentIconKey(string name, FluentIconStyle style, int size)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name.ToLowerInvariant();
        Style = style;
        Size = size;
    }

    /// <summary>Lower-invariant icon name.</summary>
    public string Name { get; }

    /// <summary>Regular or Filled.</summary>
    public FluentIconStyle Style { get; }

    /// <summary>Design size.</summary>
    public int Size { get; }
}

/// <summary>
/// Backing store for the <c>FluentIcons</c> catalogue. Generated module initializers call
/// <see cref="Register"/> at startup; reads may happen on any thread, so every operation takes a lock.
/// </summary>
public static class FluentIconRegistry
{
    private static readonly object _gate = new();
    private static readonly Dictionary<FluentIconKey, FluentIcon> _icons = new();

    /// <summary>
    /// Registers an icon. A later registration with the same name, style and size replaces the earlier one.
    /// </summary>
    /// <param name="icon">The icon to register.</param>
    public static void Register(FluentIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);

        var key = new FluentIconKey(icon.Name, icon.Style, icon.Size);
        lock (_gate)
        {
            _icons[key] = icon;
        }
    }

    /// <summary>
    /// Tries to retrieve a registered icon by name, style and size. The name is matched case-insensitively.
    /// </summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size.</param>
    /// <param name="icon">The matching icon, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when found.</returns>
    public static bool TryGet(string name, FluentIconStyle style, int size, out FluentIcon? icon)
    {
        var key = new FluentIconKey(name, style, size);
        lock (_gate)
        {
            return _icons.TryGetValue(key, out icon);
        }
    }

    /// <summary>
    /// Returns a snapshot of all registered icons. Later registrations do not affect the returned collection.
    /// </summary>
    public static IReadOnlyCollection<FluentIcon> Icons
    {
        get
        {
            lock (_gate)
            {
                return _icons.Values.ToArray();
            }
        }
    }

    /// <summary>
    /// Returns the registered design sizes for an icon name and style, sorted ascending.
    /// </summary>
    /// <param name="name">Canonical icon name.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <returns>The sizes, sorted ascending. Empty when nothing is registered for the name and style.</returns>
    public static IEnumerable<int> SizesFor(string name, FluentIconStyle style)
    {
        ArgumentNullException.ThrowIfNull(name);

        var lowerName = name.ToLowerInvariant();
        int[] sizes;
        lock (_gate)
        {
            sizes = _icons.Keys
                .Where(k => k.Name == lowerName && k.Style == style)
                .Select(k => k.Size)
                .ToArray();
        }

        Array.Sort(sizes);
        return sizes;
    }

    /// <summary>Number of registered icons (distinct name, style and size combinations).</summary>
    public static int Count
    {
        get
        {
            lock (_gate)
            {
                return _icons.Count;
            }
        }
    }

    /// <summary>
    /// Removes all registered icons. For tests only.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Clear()
    {
        lock (_gate)
        {
            _icons.Clear();
        }
    }
}
