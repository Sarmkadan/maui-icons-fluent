using System.Globalization;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class FluentIconTests
{
    private static byte[] SamplePath() =>
        new FluentIconPathWriter()
            .MoveTo(2, 2)
            .LineTo(10, 2)
            .QuadTo(12, 4, 10, 6)
            .CubicTo(8, 8, 6, 8, 4, 6)
            .Close()
            .ToArray();

    [Fact]
    public void Constructor_StoresNameStyleSizeAndPathData()
    {
        var data = SamplePath();

        var icon = new FluentIcon("Home", FluentIconStyle.Filled, 24, data);

        Assert.Equal("Home", icon.Name);
        Assert.Equal(FluentIconStyle.Filled, icon.Style);
        Assert.Equal(24, icon.Size);
        Assert.Equal(data, icon.PathData.ToArray());
    }

    [Fact]
    public void ToSvgPath_FormatsEachCommandFromPathWriter()
    {
        // The output keeps a space after each command letter, as FluentIconSvgPathTests expects.
        var icon = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());

        Assert.Equal("M 2 2 L 10 2 Q 12 4 10 6 C 8 8 6 8 4 6 Z", icon.ToSvgPath());
    }

    [Fact]
    public void ToSvgPath_FormatsFractionsWithAtMostThreeDecimalsAndInvariantSeparator()
    {
        var data = new FluentIconPathWriter()
            .MoveTo(0.5f, 1.25f)
            .ToArray();
        var icon = new FluentIcon("Home", FluentIconStyle.Regular, 24, data);

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("M 0.5 1.25", icon.ToSvgPath());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ToSvgPath_IsCachedAndReturnsSameInstance()
    {
        var icon = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());

        var first = icon.ToSvgPath();
        var second = icon.ToSvgPath();

        Assert.Same(first, second);
    }

    [Fact]
    public void ToSvgPath_RoundTripsThroughSvgPathParser()
    {
        var icon = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());

        var parsed = SvgPathParser.Parse(icon.ToSvgPath());

        Assert.Equal(icon.GetCommands(), parsed);
    }

    [Fact]
    public void Equals_IgnoresNameCaseAndSharesHashCode()
    {
        var a = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());
        var b = new FluentIcon("HOME", FluentIconStyle.Filled, 24, new FluentIconPathWriter().ToArray());

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_ReturnsFalseForDifferentSize()
    {
        var a = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());
        var b = new FluentIcon("Home", FluentIconStyle.Filled, 20, SamplePath());

        Assert.False(a.Equals(b));
        Assert.False(a.Equals((object?)null));
    }

    [Fact]
    public void ToString_DescribesNameStyleAndSize()
    {
        var icon = new FluentIcon("Home", FluentIconStyle.Filled, 24, SamplePath());

        Assert.Equal("Home (Filled, 24)", icon.ToString());
    }
}
