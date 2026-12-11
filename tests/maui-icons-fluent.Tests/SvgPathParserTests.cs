using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class SvgPathParserTests
{
    private const string AddIconPath =
        "M11.883 3.007 12 3a1 1 0 0 1 .993.883L13 4v7h7a1 1 0 0 1 .993.883L21 12a1 1 0 0 1-.883.993L20 13h-7v7a1 1 0 0 1-.883.993L12 21a1 1 0 0 1-.993-.883L11 20v-7H4a1 1 0 0 1-.993-.883L3 12a1 1 0 0 1 .883-.993L4 11h7V4a1 1 0 0 1 .883-.993L12 3l-.117.007Z";

    [Fact]
    public void Parse_AbsoluteMoveLineClose_YieldsExpectedCommands()
    {
        var commands = SvgPathParser.Parse("M2 2 L10 2 L10 10 Z");

        Assert.Equal(
            [
                PathCommand.MoveTo(2, 2),
                PathCommand.LineTo(10, 2),
                PathCommand.LineTo(10, 10),
                PathCommand.Close(),
            ],
            commands);
    }

    [Fact]
    public void Parse_RelativeCommands_ResolveToSameAbsoluteOutput()
    {
        var absolute = SvgPathParser.Parse("M2 2 L10 2 L10 10 Z");
        var relative = SvgPathParser.Parse("m2 2 l8 0 l0 8 z");

        Assert.Equal(absolute, relative);
    }

    [Fact]
    public void Parse_HorizontalAndVertical_CarryTheUntouchedCoordinate()
    {
        // Absolute: H10 keeps y=3, V7 keeps x=10. Relative: h-3 and v-6 move from (10,7).
        var commands = SvgPathParser.Parse("M2 3 H10 V7 h-3 v-6");

        Assert.Equal(
            [
                PathCommand.MoveTo(2, 3),
                PathCommand.LineTo(10, 3),
                PathCommand.LineTo(10, 7),
                PathCommand.LineTo(7, 7),
                PathCommand.LineTo(7, 1),
            ],
            commands);
    }

    [Fact]
    public void Parse_ImplicitRepetitionAfterMove_YieldsLineTos()
    {
        var commands = SvgPathParser.Parse("M0 0 1 1 2 2");

        Assert.Equal(
            [
                PathCommand.MoveTo(0, 0),
                PathCommand.LineTo(1, 1),
                PathCommand.LineTo(2, 2),
            ],
            commands);
    }

    [Fact]
    public void Parse_CompactNumbers_SplitOnSignsAndSecondDecimalPoint()
    {
        // Tokens: 10, -5.5, .5e1 (= 5), 2 (y of the implicit LineTo), then L 1 2.
        // The brief's literal "M10-5.5.5e1L1,2" has no y for the implicit LineTo and is malformed.
        var commands = SvgPathParser.Parse("M10-5.5.5e1 2L1,2");

        Assert.Equal(
            [
                PathCommand.MoveTo(10, -5.5f),
                PathCommand.LineTo(5, 2),
                PathCommand.LineTo(1, 2),
            ],
            commands);
    }

    [Fact]
    public void Parse_SmoothCubic_ReflectsPreviousSecondControlPoint()
    {
        var commands = SvgPathParser.Parse("M0 0 C0 10 10 10 10 0 S20 -10 20 0");

        var previous = commands[1];
        var smooth = commands[2];
        Assert.Equal(FluentIconPathOpCode.CubicTo, smooth.Op);

        // The reflected first control point is 2 * end - previous second control point.
        float expectedX = 2 * previous.X2 - previous.X1;
        float expectedY = 2 * previous.Y2 - previous.Y1;
        Assert.Equal(expectedX, smooth.X0);
        Assert.Equal(expectedY, smooth.Y0);
        Assert.Equal(10f, smooth.X0);
        Assert.Equal(-10f, smooth.Y0);
    }

    [Fact]
    public void Parse_SmoothQuad_ReflectsPreviousControlPoint()
    {
        var commands = SvgPathParser.Parse("M0 0 Q5 10 10 0 T20 0");

        var previous = commands[1];
        var smooth = commands[2];
        Assert.Equal(FluentIconPathOpCode.QuadTo, smooth.Op);

        // The reflected control point is 2 * end - previous control point.
        float expectedX = 2 * previous.X1 - previous.X0;
        float expectedY = 2 * previous.Y1 - previous.Y0;
        Assert.Equal(expectedX, smooth.X0);
        Assert.Equal(expectedY, smooth.Y0);
        Assert.Equal(15f, smooth.X0);
        Assert.Equal(-10f, smooth.Y0);
        Assert.Equal(20f, smooth.X1);
        Assert.Equal(0f, smooth.Y1);
    }

    [Fact]
    public void Parse_Arc_EmitsOnlyCubicsEndingAtTarget()
    {
        // A half circle of radius 10 from (0,0) to (20,0) is split into two 90-degree cubics.
        var commands = SvgPathParser.Parse("M0 0 A10 10 0 0 1 20 0");

        Assert.Equal(PathCommand.MoveTo(0, 0), commands[0]);

        var segments = commands.Skip(1).ToList();
        Assert.True(segments.Count >= 2, $"Expected at least 2 cubic segments, got {segments.Count}.");
        Assert.All(segments, segment => Assert.Equal(FluentIconPathOpCode.CubicTo, segment.Op));

        var end = segments[^1];
        Assert.InRange(end.X2, 20 - 1e-3f, 20 + 1e-3f);
        Assert.InRange(end.Y2, -1e-3f, 1e-3f);
    }

    [Fact]
    public void Parse_FluentAddIcon_ParsesAndEndsWithClose()
    {
        var commands = SvgPathParser.Parse(AddIconPath);

        Assert.Equal(FluentIconPathOpCode.MoveTo, commands[0].Op);
        Assert.Equal(FluentIconPathOpCode.Close, commands[^1].Op);
    }

    [Fact]
    public void Parse_UnknownCommand_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => SvgPathParser.Parse("M0 0 X1 1"));
    }

    [Theory]
    [InlineData("M1e39 0", 1)]
    [InlineData("M0 0L1 -4e38", 7)]
    public void Parse_NumberOverflowingFloat_ThrowsFormatExceptionWithIndex(string d, int index)
    {
        var ex = Assert.Throws<FormatException>(() => SvgPathParser.Parse(d));
        Assert.Contains($"index {index}", ex.Message);
    }

    [Fact]
    public void Parse_TinyExponent_ParsesAsZero()
    {
        var commands = SvgPathParser.Parse("M1e-50 0");

        Assert.Equal([PathCommand.MoveTo(0, 0)], commands);
    }

    [Fact]
    public void Parse_MaxFloatLiteral_Parses()
    {
        var commands = SvgPathParser.Parse("M3.4e38 0");

        Assert.Equal([PathCommand.MoveTo(3.4e38f, 0)], commands);
    }
}
