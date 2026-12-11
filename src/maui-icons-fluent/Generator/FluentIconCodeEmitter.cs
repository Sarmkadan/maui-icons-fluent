using System.Globalization;
using System.Text;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Generator;

/// <summary>
/// An icon as read from the Fluent UI System Icons catalogue at build time.
/// </summary>
/// <param name="Name">Canonical icon name, e.g. <c>Home</c>. Forms the start of the member name.</param>
/// <param name="Style">Regular or Filled.</param>
/// <param name="Size">Design size in device-independent units.</param>
/// <param name="SvgPathData">The SVG <c>d</c> attribute of the icon's path.</param>
public sealed record FluentIconDefinition(string Name, FluentIconStyle Style, int Size, string SvgPathData);

/// <summary>
/// Emits the C# source that the build-time source generator adds to the <c>FluentIcons</c> partial class.
/// Each SVG path is parsed and encoded with <see cref="FluentIconPathWriter"/> and embedded as a byte array,
/// so no SVG parsing happens at runtime.
/// </summary>
public static class FluentIconCodeEmitter
{
    /// <summary>Design size that gets no suffix in the member name. Fluent icons are drawn on a 24-unit grid.</summary>
    private const int DefaultSize = 24;

    /// <summary>Number of bytes written per line of an emitted byte array.</summary>
    private const int BytesPerLine = 16;

    /// <summary>
    /// Members already declared by <c>FluentIcons</c> or inherited from <see cref="object"/>. An icon whose member name
    /// is in this set gets an <c>Icon</c> suffix, because a property with the same name would not compile.
    /// </summary>
    private static readonly HashSet<string> ReservedMembers = new(StringComparer.Ordinal)
    {
        "Count", "Get", "TryGet", "All", "Names", "WithStyle", "WithSize", "SizesOf",
        "Resolve", "ClosestSize", "Snapshot", "ValidateStyle", "DefaultSize", "RegisterGenerated",
        "Equals", "GetHashCode", "ToString", "GetType", "ReferenceEquals", "MemberwiseClone", "Finalize",
    };

    /// <summary>
    /// Produces a file that declares one property, one backing field and one registration call per icon.
    /// </summary>
    /// <param name="definitions">The icons to emit. Each one must map to a unique member name.</param>
    /// <param name="namespace">Namespace of the emitted partial class.</param>
    /// <returns>The C# source text, with LF line endings.</returns>
    /// <exception cref="ArgumentException">
    /// A definition is null, has no name, has a null path or a size outside <see cref="FluentIconSizes.All"/>,
    /// two definitions map to the same member name, a style is not a defined <see cref="FluentIconStyle"/> value,
    /// or <paramref name="namespace"/> is not a dot-separated C# identifier list.
    /// </exception>
    /// <exception cref="FormatException">An icon's <c>SvgPathData</c> is not a valid SVG path.</exception>
    public static string Emit(IEnumerable<FluentIconDefinition> definitions, string @namespace = "MauiIcons.Fluent")
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(@namespace);
        if (!IsValidNamespace(@namespace))
        {
            throw new ArgumentException($"'{@namespace}' is not a valid namespace name.", nameof(@namespace));
        }

        var entries = new List<Entry>();
        var members = new HashSet<string>(StringComparer.Ordinal);

        var index = -1;
        foreach (var definition in definitions)
        {
            index++;
            if (definition is null)
            {
                throw new ArgumentException($"Definition at index {index} is null.", nameof(definitions));
            }

            if (string.IsNullOrWhiteSpace(definition.Name))
            {
                throw new ArgumentException($"Definition at index {index} has an empty name.", nameof(definitions));
            }

            if (definition.SvgPathData is null)
            {
                throw new ArgumentException($"Icon '{definition.Name}' has no path data.", nameof(definitions));
            }

            if (!FluentIconSizes.IsValid(definition.Size))
            {
                throw new ArgumentException(
                    $"Icon '{definition.Name}' has unsupported size {definition.Size}; expected one of {string.Join(", ", FluentIconSizes.All)}.",
                    nameof(definitions));
            }

            if (!Enum.IsDefined(definition.Style))
            {
                throw new ArgumentException($"Icon '{definition.Name}' has an undefined style: {definition.Style}.", nameof(definitions));
            }

            var member = ToMemberName(definition);
            if (!members.Add(member))
            {
                throw new ArgumentException(
                    $"Icon '{definition.Name}' ({definition.Style}, {definition.Size}) maps to member '{member}', which is already taken.",
                    nameof(definitions));
            }

            entries.Add(new Entry(definition, member, EncodePath(definition)));
        }

        var sb = new StringBuilder();
        sb.Append("// <auto-generated/>\n");
        sb.Append("#nullable enable\n\n");
        sb.Append("namespace ").Append(@namespace).Append(";\n\n");
        sb.Append("public static partial class FluentIcons\n{\n");

        foreach (var entry in entries)
        {
            sb.Append("    public static FluentIcon ").Append(entry.Member)
              .Append(" => ").Append(FieldName(entry.Member)).Append(";\n");
        }

        foreach (var entry in entries)
        {
            sb.Append("\n    private static readonly FluentIcon ").Append(FieldName(entry.Member))
              .Append(" = new(").Append(Literal(entry.Definition.Name))
              .Append(", FluentIconStyle.").Append(entry.Definition.Style)
              .Append(", ").Append(entry.Definition.Size.ToString(CultureInfo.InvariantCulture))
              .Append(", new byte[] {\n");
            AppendBytes(sb, entry.Data);
            sb.Append("    });\n");
        }

        sb.Append("\n    [System.Runtime.CompilerServices.ModuleInitializer]\n");
        sb.Append("    internal static void RegisterGenerated()\n    {\n");
        foreach (var entry in entries)
        {
            sb.Append("        global::MauiIcons.Fluent.Internal.FluentIconRegistry.Register(")
              .Append(FieldName(entry.Member)).Append(");\n");
        }

        sb.Append("    }\n}\n");
        return sb.ToString();
    }

    /// <summary>
    /// Builds the member name for an icon: the name with non-alphanumerics removed, a leading
    /// <c>_</c> if it starts with a digit, then <c>Filled</c> for the filled style and the size when it is not 24.
    /// For example <c>home</c>/Filled/16 becomes <c>HomeFilled16</c>. A result that equals a member already on
    /// <c>FluentIcons</c> (such as <c>get</c> becoming <c>Get</c>) gets an <c>Icon</c> suffix, giving <c>GetIcon</c>.
    /// </summary>
    /// <param name="definition">The icon.</param>
    /// <returns>A valid C# identifier.</returns>
    /// <exception cref="ArgumentException">The name contains no ASCII letters or digits.</exception>
    internal static string ToMemberName(FluentIconDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var builder = new StringBuilder(definition.Name.Length + 8);
        foreach (var c in definition.Name)
        {
            if (char.IsAsciiLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        if (builder.Length == 0)
        {
            throw new ArgumentException($"Icon name '{definition.Name}' has no ASCII letters or digits.", nameof(definition));
        }

        builder[0] = char.ToUpperInvariant(builder[0]);
        if (char.IsDigit(builder[0]))
        {
            builder.Insert(0, '_');
        }

        if (definition.Style == FluentIconStyle.Filled)
        {
            builder.Append("Filled");
        }

        if (definition.Size != DefaultSize)
        {
            builder.Append(definition.Size.ToString(CultureInfo.InvariantCulture));
        }

        var member = builder.ToString();
        return ReservedMembers.Contains(member) ? member + "Icon" : member;
    }

    /// <summary>
    /// Parses the icon's SVG path and encodes it in the compact format read by <see cref="FluentIconPathReader"/>.
    /// </summary>
    private static byte[] EncodePath(FluentIconDefinition definition)
    {
        List<PathCommand> commands;
        try
        {
            commands = SvgPathParser.Parse(definition.SvgPathData);
        }
        catch (FormatException ex)
        {
            throw new FormatException($"Icon '{definition.Name}' has an invalid path: {ex.Message}", ex);
        }

        var writer = new FluentIconPathWriter();
        foreach (var command in commands)
        {
            switch (command.Op)
            {
                case FluentIconPathOpCode.MoveTo:
                    writer.MoveTo(command.X0, command.Y0);
                    break;

                case FluentIconPathOpCode.LineTo:
                    writer.LineTo(command.X0, command.Y0);
                    break;

                case FluentIconPathOpCode.QuadTo:
                    writer.QuadTo(command.X0, command.Y0, command.X1, command.Y1);
                    break;

                case FluentIconPathOpCode.CubicTo:
                    writer.CubicTo(command.X0, command.Y0, command.X1, command.Y1, command.X2, command.Y2);
                    break;

                case FluentIconPathOpCode.Close:
                    writer.Close();
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Icon '{definition.Name}' produced unsupported path opcode {command.Op}.");
            }
        }

        return writer.ToArray();
    }

    /// <summary>
    /// Writes the bytes as comma-separated hex literals, <see cref="BytesPerLine"/> per line.
    /// </summary>
    private static void AppendBytes(StringBuilder sb, byte[] data)
    {
        for (var i = 0; i < data.Length; i++)
        {
            if (i % BytesPerLine == 0)
            {
                sb.Append("        ");
            }

            sb.Append("0x").Append(data[i].ToString("X2", CultureInfo.InvariantCulture)).Append(',');

            var endOfLine = i % BytesPerLine == BytesPerLine - 1 || i == data.Length - 1;
            sb.Append(endOfLine ? '\n' : ' ');
        }
    }

    /// <summary>
    /// Whether the value is one or more identifiers separated by dots. Each identifier may start with <c>@</c>
    /// and otherwise uses ASCII letters, digits and underscores, starting with a letter or underscore.
    /// </summary>
    private static bool IsValidNamespace(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        foreach (var part in value.Split('.'))
        {
            var start = part.StartsWith('@') ? 1 : 0;
            if (start == part.Length || !(char.IsAsciiLetter(part[start]) || part[start] == '_'))
            {
                return false;
            }

            for (var i = start + 1; i < part.Length; i++)
            {
                if (!(char.IsAsciiLetterOrDigit(part[i]) || part[i] == '_'))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Backing field name for a member: <c>_</c> followed by the member name with a lower-case first letter.</summary>
    private static string FieldName(string member) => "_" + char.ToLowerInvariant(member[0]) + member[1..];

    /// <summary>
    /// Formats a C# string literal. Backslashes, quotes, <c>\n</c>, <c>\r</c>, <c>\t</c> and <c>\0</c> get short escapes;
    /// other control characters, U+2028/U+2029 and unpaired surrogates get <c>\uXXXX</c> escapes, so the literal
    /// stays on one line and cannot end the string early.
    /// </summary>
    private static string Literal(string value)
    {
        var sb = new StringBuilder(value.Length + 2).Append('"');
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\0': sb.Append("\\0"); break;
                default:
                    if (char.IsControl(c) || c is '\u2028' or '\u2029' || (char.IsSurrogate(c) && !IsPairedSurrogate(value, i)))
                    {
                        sb.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        return sb.Append('"').ToString();
    }

    /// <summary>Whether the surrogate at <paramref name="index"/> is half of a valid surrogate pair.</summary>
    private static bool IsPairedSurrogate(string value, int index) =>
        char.IsHighSurrogate(value[index])
            ? index + 1 < value.Length && char.IsLowSurrogate(value[index + 1])
            : index > 0 && char.IsHighSurrogate(value[index - 1]);

    /// <summary>An icon ready to emit: its definition, member name and encoded path.</summary>
    private sealed record Entry(FluentIconDefinition Definition, string Member, byte[] Data);
}
