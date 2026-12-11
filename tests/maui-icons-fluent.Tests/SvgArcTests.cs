using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class SvgArcTests
{
    [Fact]
    public void Arc_SameEndpoints_EmitsNothing()
    {
        var commands = SvgPathParser.Parse("M5 5A3 3 0 0 1 5 5");

        Assert.Equal([PathCommand.MoveTo(5, 5)], commands);
    }

    [Theory]
    [InlineData("M0 0A0 5 0 0 1 10 0")]
    [InlineData("M0 0A5 0 0 0 1 10 0")]
    public void Arc_ZeroRadius_EmitsLineTo(string d)
    {
        var commands = SvgPathParser.Parse(d);

        Assert.Equal(
            [
                PathCommand.MoveTo(0, 0),
                PathCommand.LineTo(10, 0),
            ],
            commands);
    }

    [Fact]
    public void Arc_NegativeRadius_SameAsPositive()
    {
        var positive = SvgPathParser.Parse("M0 0A5 4 30 1 0 8 6");
        var negative = SvgPathParser.Parse("M0 0A-5 -4 30 1 0 8 6");

        Assert.Equal(positive, negative);
    }

    [Fact]
    public void Arc_RadiusTooSmall_IsScaledToHalfCircle()
    {
        // Radius 1 cannot span a chord of 10, so it is scaled up to 5 and the arc is a half circle
        // centred at (5, 0). A half circle needs two 90-degree cubics.
        var commands = SvgPathParser.Parse("M0 0A1 1 0 0 1 10 0");

        var cubics = commands.Skip(1).ToList();
        Assert.Equal(3, commands.Count);
        Assert.All(cubics, cubic => Assert.Equal(FluentIconPathOpCode.CubicTo, cubic.Op));
        Assert.Equal(10f, cubics[^1].X2);
        Assert.Equal(0f, cubics[^1].Y2);

        for (int i = 0; i < cubics.Count; i++)
        {
            var (x, y) = Midpoint(commands[i], cubics[i]);
            double distance = Math.Sqrt((x - 5) * (x - 5) + y * y);
            Assert.InRange(distance, 5 - 0.01, 5 + 0.01);
        }
    }

    [Theory]
    // Chord (0,0)-(5,5) with radius 5: the minor arc is a 90-degree sweep, the major arc is 270 degrees.
    // The sweep flag alone decides which side of the chord the arc bulges to: positive x/y offset for
    // sweep 0 and negative for sweep 1, regardless of the large-arc flag.
    [InlineData(0, 0, 1, 1)]
    [InlineData(1, 0, 3, 1)]
    [InlineData(0, 1, 1, -1)]
    [InlineData(1, 1, 3, -1)]
    public void Arc_FlagCombinations_ProduceExpectedSweep(int largeArc, int sweep, int expectedSegments, int expectedSide)
    {
        var commands = SvgPathParser.Parse($"M0 0A5 5 0 {largeArc} {sweep} 5 5");

        var cubics = commands.Skip(1).ToList();
        Assert.Equal(expectedSegments, cubics.Count);
        Assert.All(cubics, cubic => Assert.Equal(FluentIconPathOpCode.CubicTo, cubic.Op));

        // The middle cubic contains the midpoint of the arc (exact for one segment and for three).
        var (x, y) = Midpoint(commands[expectedSegments / 2], cubics[expectedSegments / 2]);
        double offset = 5 * y - 5 * x;
        Assert.Equal(expectedSide, Math.Sign(offset));
    }

    [Fact]
    public void Arc_Exactly90Degrees_IsOneSegment()
    {
        // The chord (0,0)-(5,5) with radius 5 subtends exactly 90 degrees; the epsilon keeps it to one cubic.
        var commands = SvgPathParser.Parse("M0 0A5 5 0 0 1 5 5");

        Assert.Equal(2, commands.Count);
        Assert.Equal(FluentIconPathOpCode.CubicTo, commands[1].Op);
        Assert.Equal(5f, commands[1].X2);
        Assert.Equal(5f, commands[1].Y2);
    }

    [Fact]
    public void Arc_FullRotation_Rotated45Degrees_EndpointExact()
    {
        var commands = SvgPathParser.Parse("M3 4A10 4 45 1 1 7 9");

        var cubics = commands.Skip(1).ToList();
        Assert.True(cubics.Count >= 2, $"Expected at least 2 cubic segments, got {cubics.Count}.");
        Assert.All(cubics, cubic => Assert.Equal(FluentIconPathOpCode.CubicTo, cubic.Op));

        // The final segment ends exactly at the target.
        Assert.Equal(7f, cubics[^1].X2);
        Assert.Equal(9f, cubics[^1].Y2);
    }

    [Fact]
    public void Arc_CompactFlags_Parse()
    {
        var compact = SvgPathParser.Parse("M0 0a1 1 0 01 2 0");
        var spaced = SvgPathParser.Parse("M0 0a1 1 0 0 1 2 0");

        Assert.Equal(spaced, compact);
    }

    [Fact]
    public void Arc_InvalidFlag_ThrowsFormatException()
    {
        var ex = Assert.Throws<FormatException>(() => SvgPathParser.Parse("M0 0A1 1 0 2 1 2 0"));

        Assert.Contains("at index", ex.Message);
    }

    private static (float X, float Y) EndPoint(PathCommand command) =>
        command.Op == FluentIconPathOpCode.CubicTo ? (command.X2, command.Y2) : (command.X0, command.Y0);

    /// <summary>Evaluates the cubic at t = 0.5 with de Casteljau's algorithm, starting from the previous command's end point.</summary>
    private static (double X, double Y) Midpoint(PathCommand previous, PathCommand cubic)
    {
        var (sx, sy) = EndPoint(previous);
        var p0 = ((double)sx, (double)sy);
        var p1 = ((double)cubic.X0, (double)cubic.Y0);
        var p2 = ((double)cubic.X1, (double)cubic.Y1);
        var p3 = ((double)cubic.X2, (double)cubic.Y2);

        var q0 = Lerp(p0, p1);
        var q1 = Lerp(p1, p2);
        var q2 = Lerp(p2, p3);
        var r0 = Lerp(q0, q1);
        var r1 = Lerp(q1, q2);
        return Lerp(r0, r1);
    }

    private static (double X, double Y) Lerp((double X, double Y) a, (double X, double Y) b) =>
        ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
}
