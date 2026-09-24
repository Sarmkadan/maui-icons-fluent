namespace MauiIcons.Fluent;

/// <summary>
/// An immutable, pre-compiled Fluent UI System icon.
/// Instances are produced by the source generator at build time; no font or SVG
/// parsing happens at runtime.
/// </summary>
public sealed class FluentIcon
{
    /// <summary>
    /// Initializes a new icon. Intended for generated code only.
    /// </summary>
    /// <param name="name">Canonical icon name, e.g. <c>Home</c>.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size in device-independent units (16, 20, 24, 28, 32, 48).</param>
    /// <param name="pathData">Pre-compiled path commands in the internal compact format.</param>
    public FluentIcon(string name, FluentIconStyle style, int size, ReadOnlyMemory<byte> pathData)
    {
        throw new NotImplementedException();
    }

    /// <summary>Canonical icon name as in the Fluent UI System Icons catalogue.</summary>
    public string Name => throw new NotImplementedException();

    /// <summary>Regular or Filled.</summary>
    public FluentIconStyle Style => throw new NotImplementedException();

    /// <summary>Native design size of the icon in device-independent units.</summary>
    public int Size => throw new NotImplementedException();

    /// <summary>
    /// Pre-compiled path data. The format is an implementation detail of this package
    /// and is consumed by <see cref="IFluentIconRenderer"/>.
    /// </summary>
    public ReadOnlyMemory<byte> PathData => throw new NotImplementedException();

    /// <summary>
    /// Returns the icon geometry as an SVG path <c>d</c> attribute string.
    /// Useful for interop; not used on the hot rendering path.
    /// </summary>
    public string ToSvgPath() => throw new NotImplementedException();
}
