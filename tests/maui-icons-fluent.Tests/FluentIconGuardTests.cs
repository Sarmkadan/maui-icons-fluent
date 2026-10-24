using MauiIcons.Fluent;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class FluentIconGuardTests
{
    private static readonly byte[] ValidPath = new FluentIconPathWriter()
        .MoveTo(0, 0)
        .LineTo(10, 0)
        .Close()
        .ToArray();

    // --- name ---

    [Fact]
    public void Constructor_ThrowsOnNullName()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FluentIcon(null!, FluentIconStyle.Regular, 24, ValidPath));
        Assert.Equal("name", ex.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Constructor_ThrowsOnEmptyOrWhiteSpaceName(string name)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new FluentIcon(name, FluentIconStyle.Regular, 24, ValidPath));
        Assert.Equal("name", ex.ParamName);
    }

    // --- style ---

    [Fact]
    public void Constructor_ThrowsOnUndefinedStyle()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FluentIcon("Home", (FluentIconStyle)7, 24, ValidPath));
        Assert.Equal("style", ex.ParamName);
    }

    // --- size ---

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(25)]
    public void Constructor_ThrowsOnInvalidSize(int size)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FluentIcon("Home", FluentIconStyle.Regular, size, ValidPath));
        Assert.Equal("size", ex.ParamName);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(28)]
    [InlineData(32)]
    [InlineData(48)]
    public void Constructor_AcceptsEveryDefinedSize(int size)
    {
        var icon = new FluentIcon("Home", FluentIconStyle.Regular, size, ValidPath);

        Assert.Equal(size, icon.Size);
    }

    [Fact]
    public void FluentIconSizes_ListsDefinedSizesInAscendingOrder()
    {
        Assert.Equal(new[] { 16, 20, 24, 28, 32, 48 }, FluentIconSizes.All);
    }

    // --- path data ---

    [Fact]
    public void Constructor_ThrowsOnEmptyPathData()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new FluentIcon("Home", FluentIconStyle.Regular, 24, ReadOnlyMemory<byte>.Empty));
        Assert.Equal("pathData", ex.ParamName);
    }

    [Theory]
    [InlineData(0x00)]
    [InlineData(0x02)]
    [InlineData(0xFF)]
    public void Constructor_ThrowsOnWrongHeader(byte header)
    {
        byte[] data = [header, 0x00];

        var ex = Assert.Throws<ArgumentException>(() =>
            new FluentIcon("Home", FluentIconStyle.Regular, 24, data));
        Assert.Equal("pathData", ex.ParamName);
    }

    [Fact]
    public void Constructor_AcceptsHeaderOnlyPath()
    {
        var icon = new FluentIcon("Home", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());

        Assert.Empty(icon.GetCommands());
    }
}
