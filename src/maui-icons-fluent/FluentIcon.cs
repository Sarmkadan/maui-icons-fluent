namespace MauiIcons.Fluent;

/// <summary>
/// An immutable, pre-compiled Fluent UI System icon.
/// Instances are produced by the source generator at build time; no font or SVG
/// parsing happens at runtime.
/// </summary>
public sealed class FluentIcon : IEquatable<FluentIcon>
{
    private readonly string _name;
    private readonly FluentIconStyle _style;
    private readonly int _size;
    private readonly ReadOnlyMemory<byte> _pathData;

    /// <summary>
    /// Initializes a new icon. Intended for generated code only.
    /// </summary>
    /// <param name="name">Canonical icon name, e.g. <c>Home</c>.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size in device-independent units (16, 20, 24, 28, 32, 48).</param>
    /// <param name="pathData">Pre-compiled path commands in the internal compact format.</param>
    public FluentIcon(string name, FluentIconStyle style, int size, ReadOnlyMemory<byte> pathData)
    {
        _name = name;
        _style = style;
        _size = size;
        _pathData = pathData;
    }

    /// <summary>Canonical icon name as in the Fluent UI System Icons catalogue.</summary>
    public string Name => _name;

    /// <summary>Regular or Filled.</summary>
    public FluentIconStyle Style => _style;

    /// <summary>Native design size of the icon in device-independent units.</summary>
    public int Size => _size;

    /// <summary>
    /// Pre-compiled path data. The format is an implementation detail of this package
    /// and is consumed by <see cref="IFluentIconRenderer"/>.
    /// </summary>
    public ReadOnlyMemory<byte> PathData => _pathData;

    /// <summary>
    /// Returns the icon geometry as an SVG path <c>d</c> attribute string.
    /// Useful for interop; not used on the hot rendering path.
    /// </summary>
    public string ToSvgPath() => throw new NotImplementedException();

    /// <summary>
    /// Returns a readable description of the icon, e.g. <c>Home (Filled, 24)</c>.
    /// </summary>
    public override string ToString() => $"{Name} ({Style}, {Size})";

    /// <summary>
    /// Two icons are equal when their names (case-insensitive), styles and sizes match.
    /// Path data is not compared.
    /// </summary>
    /// <param name="other">The icon to compare with.</param>
    /// <returns><c>true</c> if the icons are equal; otherwise <c>false</c>.</returns>
    public bool Equals(FluentIcon? other) =>
        other is not null
        && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase)
        && Style == other.Style
        && Size == other.Size;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is FluentIcon other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Name), Style, Size);
}
