using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class FluentIconPathFormatTests
{
    /// <summary>Coordinates are quantized to 1/64 units.</summary>
    private const float Tolerance = 1f / 64f;

    [Fact]
    public void RoundTrip_PreservesEveryCommandWithinOneSixtyFourth()
    {
        var data = new FluentIconPathWriter()
            .MoveTo(1, 2)
            .LineTo(3.5f, -4.25f)
            .QuadTo(5, 6, 7, 8.125f)
            .CubicTo(9, 10, 11.5f, 12, 13, 14)
            .Close()
            .ToArray();

        var commands = ReadPath(data);

        AssertCommandsWithinTolerance(
            [
                PathCommand.MoveTo(1, 2),
                PathCommand.LineTo(3.5f, -4.25f),
                PathCommand.QuadTo(5, 6, 7, 8.125f),
                PathCommand.CubicTo(9, 10, 11.5f, 12, 13, 14),
                PathCommand.Close(),
            ],
            commands);
    }

    [Fact]
    public void ToArray_StartsWithHeaderAndEndsWithEndOpCode()
    {
        var data = new FluentIconPathWriter().MoveTo(1, 2).Close().ToArray();

        Assert.Equal((byte)0x01, data[0]);
        Assert.Equal((byte)FluentIconPathOpCode.End, data[^1]);
    }

    [Fact]
    public void ToArray_CalledTwice_ReturnsIdenticalArrays()
    {
        var writer = new FluentIconPathWriter()
            .MoveTo(1, 2)
            .CubicTo(3, 4, 5, 6, 7, 8);

        var first = writer.ToArray();
        var second = writer.ToArray();

        Assert.Equal(first, second);
    }

    [Fact]
    public void RoundTrip_NegativeAndLargeCoordinatesSurvive()
    {
        var data = new FluentIconPathWriter()
            .MoveTo(-123.5f, 4000f)
            .LineTo(4000f, -123.5f)
            .QuadTo(-4000f, -4000f, 123.5f, -0.25f)
            .CubicTo(-1f, 1f, -123.5f, 4000f, 4000f, -4000f)
            .ToArray();

        var commands = ReadPath(data);

        AssertCommandsWithinTolerance(
            [
                PathCommand.MoveTo(-123.5f, 4000f),
                PathCommand.LineTo(4000f, -123.5f),
                PathCommand.QuadTo(-4000f, -4000f, 123.5f, -0.25f),
                PathCommand.CubicTo(-1f, 1f, -123.5f, 4000f, 4000f, -4000f),
            ],
            commands);
    }

    [Fact]
    public void Read_HeaderOtherThanVersionOne_ThrowsInvalidDataException()
    {
        var data = new byte[] { 0x02, (byte)FluentIconPathOpCode.End };

        Assert.Throws<InvalidDataException>(() => ReadPath(data));
    }

    [Fact]
    public void Read_TruncatedStream_ThrowsInvalidDataException()
    {
        var valid = new FluentIconPathWriter()
            .MoveTo(1, 2)
            .LineTo(3, 4)
            .QuadTo(5, 6, 7, 8)
            .CubicTo(9, 10, 11, 12, 13, 14)
            .Close()
            .ToArray();

        var truncated = valid[..^2];

        Assert.Throws<InvalidDataException>(() => ReadPath(truncated));
    }

    [Fact]
    public void Read_UnknownOpCode_ThrowsInvalidDataException()
    {
        var data = new byte[] { 0x01, 0x7F, (byte)FluentIconPathOpCode.End };

        Assert.Throws<InvalidDataException>(() => ReadPath(data));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(63)]
    [InlineData(-64)]
    [InlineData(8191)]
    [InlineData(-8192)]
    [InlineData(int.MaxValue / 128)]
    public void ZigZagVarint_WriteThenRead_ReturnsInput(int value)
    {
        var buffer = new List<byte>();
        FluentIconPathWriter.WriteZigZagVarint(buffer, value);

        var position = 0;
        var decoded = FluentIconPathReader.ReadZigZagVarint(buffer.ToArray(), ref position);

        Assert.Equal(value, decoded);
        Assert.Equal(buffer.Count, position);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void MoveTo_NonFinite_Throws(float value)
    {
        var writer = new FluentIconPathWriter();

        Assert.Throws<ArgumentOutOfRangeException>(() => writer.MoveTo(value, 0));
    }

    [Fact]
    public void LineTo_HugeCoordinate_Throws()
    {
        var writer = new FluentIconPathWriter();

        Assert.Throws<ArgumentOutOfRangeException>(() => writer.LineTo(1e9f, 0));
    }

    [Fact]
    public void CubicTo_InvalidLastArgument_LeavesBufferUnchanged()
    {
        var writer = new FluentIconPathWriter().MoveTo(0, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => writer.CubicTo(1, 1, 2, 2, 3, float.NaN));

        Assert.Equal(new FluentIconPathWriter().MoveTo(0, 0).ToArray(), writer.ToArray());
    }

    [Fact]
    public void LargestEncodableCoordinate_RoundTrips()
    {
        var data = new FluentIconPathWriter()
            .MoveTo(1_000_000f, -1_000_000f)
            .ToArray();

        var commands = ReadPath(data);

        AssertCommandsWithinTolerance(
            [PathCommand.MoveTo(1_000_000f, -1_000_000f)],
            commands);
    }

    private static IReadOnlyList<PathCommand> ReadPath(byte[] data) =>
        FluentIconPathReader.Read(data.AsSpan());

    private static void AssertCommandsWithinTolerance(
        IReadOnlyList<PathCommand> expected,
        IReadOnlyList<PathCommand> actual)
    {
        Assert.Equal(expected.Count, actual.Count);

        for (var i = 0; i < expected.Count; i++)
        {
            var e = expected[i];
            var a = actual[i];

            Assert.Equal(e.Op, a.Op);
            Assert.InRange(a.X0, e.X0 - Tolerance, e.X0 + Tolerance);
            Assert.InRange(a.Y0, e.Y0 - Tolerance, e.Y0 + Tolerance);
            Assert.InRange(a.X1, e.X1 - Tolerance, e.X1 + Tolerance);
            Assert.InRange(a.Y1, e.Y1 - Tolerance, e.Y1 + Tolerance);
            Assert.InRange(a.X2, e.X2 - Tolerance, e.X2 + Tolerance);
            Assert.InRange(a.Y2, e.Y2 - Tolerance, e.Y2 + Tolerance);
        }
    }
}
