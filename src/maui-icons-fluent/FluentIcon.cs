using System.Globalization;
using System.Text;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent;

/// <summary>
/// An immutable, pre-compiled Fluent UI System icon.
/// Instances are produced by the source generator at build time; no font or SVG
/// parsing happens at runtime.
/// </summary>
public sealed class FluentIcon : IEquatable<FluentIcon>
{
    /// <summary>Number format for SVG coordinates: at most three decimals, no trailing zeros.</summary>
    private const string CoordinateFormat = "0.###";

    /// <summary>Initial capacity of the SVG builder, large enough for a typical icon.</summary>
    private const int SvgCapacity = 256;

    private readonly string _name;
    private readonly FluentIconStyle _style;
    private readonly int _size;
    private readonly ReadOnlyMemory<byte> _pathData;

    /// <summary>Lazily built SVG <c>d</c> string. Safe to cache because the icon is immutable.</summary>
    private string? _svgPath;

    /// <summary>Lazily decoded path commands. Safe to cache because the icon is immutable.</summary>
    private IReadOnlyList<PathCommand>? _commands;

    /// <summary>
    /// Initializes a new icon. Intended for generated code only.
    /// </summary>
    /// <param name="name">Canonical icon name, e.g. <c>Home</c>.</param>
    /// <param name="style">Regular or Filled.</param>
    /// <param name="size">Design size in device-independent units (16, 20, 24, 28, 32, 48).</param>
    /// <param name="pathData">Pre-compiled path commands in the internal compact format.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty or white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="style"/> is not a defined value, or
    /// <paramref name="size"/> is not one of <see cref="FluentIconSizes.All"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="pathData"/> is empty or does not start with
    /// the format version byte <see cref="FluentIconPathWriter.Version"/>.</exception>
    public FluentIcon(string name, FluentIconStyle style, int size, ReadOnlyMemory<byte> pathData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!Enum.IsDefined(style))
        {
            throw new ArgumentOutOfRangeException(
                nameof(style), style, $"Undefined {nameof(FluentIconStyle)} value: {style}.");
        }

        if (!FluentIconSizes.IsValid(size))
        {
            throw new ArgumentOutOfRangeException(
                nameof(size), size, $"Size must be one of: {string.Join(", ", FluentIconSizes.All)}.");
        }

        if (pathData.IsEmpty || pathData.Span[0] != FluentIconPathWriter.Version)
        {
            throw new ArgumentException(
                $"Path data must start with format version 0x{FluentIconPathWriter.Version:X2}.",
                nameof(pathData));
        }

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
    /// <exception cref="InvalidDataException"><see cref="PathData"/> is not a valid compact path.</exception>
    public string ToSvgPath() => _svgPath ??= BuildSvgPath(GetCommands());

    /// <summary>
    /// Returns the decoded path commands in stream order. The result is decoded once and cached.
    /// </summary>
    /// <returns>The commands, without the terminating <c>End</c> record.</returns>
    /// <exception cref="InvalidDataException"><see cref="PathData"/> is not a valid compact path.</exception>
    public IReadOnlyList<PathCommand> GetCommands() => _commands ??= FluentIconPathReader.Read(_pathData);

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

    private static string BuildSvgPath(IReadOnlyList<PathCommand> commands)
    {
        var builder = new StringBuilder(SvgCapacity);

        foreach (var command in commands)
        {
            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            AppendCommand(builder, command);
        }

        return builder.ToString();
    }

    private static void AppendCommand(StringBuilder builder, PathCommand command)
    {
        switch (command.Op)
        {
            case FluentIconPathOpCode.MoveTo:
                builder.Append("M ");
                AppendPoint(builder, command.X0, command.Y0);
                break;

            case FluentIconPathOpCode.LineTo:
                builder.Append("L ");
                AppendPoint(builder, command.X0, command.Y0);
                break;

            case FluentIconPathOpCode.QuadTo:
                builder.Append("Q ");
                AppendPoint(builder, command.X0, command.Y0);
                builder.Append(' ');
                AppendPoint(builder, command.X1, command.Y1);
                break;

            case FluentIconPathOpCode.CubicTo:
                builder.Append("C ");
                AppendPoint(builder, command.X0, command.Y0);
                builder.Append(' ');
                AppendPoint(builder, command.X1, command.Y1);
                builder.Append(' ');
                AppendPoint(builder, command.X2, command.Y2);
                break;

            case FluentIconPathOpCode.Close:
                builder.Append('Z');
                break;

            default:
                throw new InvalidDataException(
                    $"Unknown path opcode 0x{(byte)command.Op:X2} in decoded commands.");
        }
    }

    private static void AppendPoint(StringBuilder builder, float x, float y)
    {
        builder.Append(x.ToString(CoordinateFormat, CultureInfo.InvariantCulture));
        builder.Append(' ');
        builder.Append(y.ToString(CoordinateFormat, CultureInfo.InvariantCulture));
    }
}
