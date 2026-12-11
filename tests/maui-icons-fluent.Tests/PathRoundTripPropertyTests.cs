using System.Globalization;
using System.Text.RegularExpressions;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class PathRoundTripPropertyTests
{
    private const int SeedCount = 200;
    private const int MaxCommands = 30;

    /// <summary>Coordinates are multiples of 1/64 in [-64, 64], i.e. integers in [-4096, 4096] divided by 64.</summary>
    private const float Scale = 64f;
    private const int CoordinateSteps = 64 * 64;

    /// <summary>A minus sign followed by zero that is not the start of a decimal such as <c>-0.5</c>.</summary>
    private static readonly Regex NegativeZero = new(@"-0(?![\d.])", RegexOptions.CultureInvariant);

    public static IEnumerable<object[]> Seeds() =>
        Enumerable.Range(1, SeedCount).Select(seed => new object[] { seed });

    [Theory]
    [MemberData(nameof(Seeds))]
    public void WriterThenReader_ReturnsGeneratedCommandsExactly(int seed)
    {
        var commands = GeneratePath(new Random(seed));

        var decoded = FluentIconPathReader.Read(Encode(commands).AsSpan());

        Assert.Equal(commands, decoded);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void SvgRoundTrip_ReencodesToOriginalBytes(int seed)
    {
        var data = Encode(GeneratePath(new Random(seed)));

        var svg = new FluentIcon("Seeded", FluentIconStyle.Filled, 24, data).ToSvgPath();
        var reencoded = Encode(SvgPathParser.Parse(svg));

        Assert.Equal(data, reencoded);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void ToSvgPath_NeverEmitsNegativeZeroOrCommas(int seed)
    {
        var svg = new FluentIcon("Seeded", FluentIconStyle.Filled, 24, Encode(GeneratePath(new Random(seed))))
            .ToSvgPath();

        Assert.DoesNotContain(',', svg);
        Assert.DoesNotMatch(NegativeZero, svg);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void SvgRoundTrip_UnderGermanCulture_MatchesInvariantOutput(int seed)
    {
        var data = Encode(GeneratePath(new Random(seed)));
        var invariantSvg = new FluentIcon("Seeded", FluentIconStyle.Filled, 24, data).ToSvgPath();

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var germanSvg = new FluentIcon("Seeded", FluentIconStyle.Filled, 24, data).ToSvgPath();
            var reencoded = Encode(SvgPathParser.Parse(germanSvg));

            Assert.Equal(invariantSvg, germanSvg);
            Assert.Equal(data, reencoded);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>
    /// Builds a path of 1 to <see cref="MaxCommands"/> commands: a <c>MoveTo</c>, then random
    /// <c>LineTo</c>, <c>QuadTo</c>, <c>CubicTo</c> or <c>Close</c> records.
    /// </summary>
    private static List<PathCommand> GeneratePath(Random random)
    {
        var count = random.Next(1, MaxCommands + 1);
        var commands = new List<PathCommand> { PathCommand.MoveTo(Coordinate(random), Coordinate(random)) };

        while (commands.Count < count)
        {
            commands.Add(RandomCommand(random));
        }

        return commands;
    }

    private static PathCommand RandomCommand(Random random) => random.Next(4) switch
    {
        0 => PathCommand.LineTo(Coordinate(random), Coordinate(random)),
        1 => PathCommand.QuadTo(Coordinate(random), Coordinate(random), Coordinate(random), Coordinate(random)),
        2 => PathCommand.CubicTo(
            Coordinate(random), Coordinate(random),
            Coordinate(random), Coordinate(random),
            Coordinate(random), Coordinate(random)),
        _ => PathCommand.Close(),
    };

    /// <summary>Returns an exact 1/64 multiple in [-64, 64]; small magnitudes (including ±1/64) are common.</summary>
    private static float Coordinate(Random random) =>
        (random.Next(-CoordinateSteps, CoordinateSteps + 1)) / Scale;

    /// <summary>Encodes commands with <see cref="FluentIconPathWriter"/>, mirroring the generator's encoder.</summary>
    private static byte[] Encode(IEnumerable<PathCommand> commands)
    {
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
                    throw new InvalidOperationException($"Unexpected opcode {command.Op}.");
            }
        }

        return writer.ToArray();
    }
}
