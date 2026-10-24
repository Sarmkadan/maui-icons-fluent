namespace MauiIcons.Fluent;

/// <summary>
/// Global configuration for the icon pack. Registered via
/// <c>MauiAppBuilder.UseFluentIcons(...)</c>.
/// </summary>
public sealed class FluentIconOptions
{
    /// <summary>Default style used when an icon is referenced without an explicit style.</summary>
    public FluentIconStyle DefaultStyle { get; set; } = FluentIconStyle.Regular;

    /// <summary>Default design size used when an icon is referenced without an explicit size.</summary>
    public int DefaultSize { get; set; } = 24;

    /// <summary>Default ARGB color (0xAARRGGBB) applied to rendered icons.</summary>
    public uint DefaultColor { get; set; } = 0xFF000000;

    /// <summary>
    /// Maximum number of rendered bitmaps kept in the in-memory cache.
    /// Set to 0 to disable caching.
    /// </summary>
    public int CacheCapacity { get; set; } = 256;

    /// <summary>
    /// Overrides the platform renderer. When null the built-in renderer for the current
    /// platform is used.
    /// </summary>
    public IFluentIconRenderer? Renderer { get; set; }

    /// <summary>
    /// Creates a shallow copy of these options. The <see cref="Renderer"/> instance is shared,
    /// not cloned.
    /// </summary>
    /// <returns>A new <see cref="FluentIconOptions"/> with the same property values.</returns>
    public FluentIconOptions Clone() => new()
    {
        DefaultStyle = DefaultStyle,
        DefaultSize = DefaultSize,
        DefaultColor = DefaultColor,
        CacheCapacity = CacheCapacity,
        Renderer = Renderer,
    };
}
