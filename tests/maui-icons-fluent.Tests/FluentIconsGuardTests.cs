using MauiIcons.Fluent;
using MauiIcons.Fluent.Internal;
using Registry = MauiIcons.Fluent.Internal.FluentIconRegistry;

namespace MauiIcons.Fluent.Tests;

[Collection("Registry")]
public class FluentIconsGuardTests
{
    // --- FluentIcons.Get: name validation ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Get_ThrowsOnBadName(string? name)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() =>
            FluentIcons.Get(name!));
        Assert.Equal("name", ex.ParamName);
    }

    // --- FluentIcons.Get: style validation ---

    [Fact]
    public void Get_ThrowsOnUndefinedStyle()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.Get("Home", (FluentIconStyle)99));
        Assert.Equal("style", ex.ParamName);
    }

    // --- FluentIcons.Get: size validation ---

    [Fact]
    public void Get_ThrowsOnNegativeSize()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.Get("Home", FluentIconStyle.Regular, -1));
        Assert.Equal("size", ex.ParamName);
    }

    // --- FluentIcons.TryGet: name validation ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryGet_ThrowsOnBadName(string? name)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() =>
            FluentIcons.TryGet(name!, FluentIconStyle.Regular, 0, out _));
        Assert.Equal("name", ex.ParamName);
    }

    // --- FluentIcons.TryGet: style validation ---

    [Fact]
    public void TryGet_ThrowsOnUndefinedStyle()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.TryGet("Home", (FluentIconStyle)99, 0, out _));
        Assert.Equal("style", ex.ParamName);
    }

    // --- FluentIcons.TryGet: size validation ---

    [Fact]
    public void TryGet_ThrowsOnNegativeSize()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.TryGet("Home", FluentIconStyle.Regular, -1, out _));
        Assert.Equal("size", ex.ParamName);
    }

    // --- FluentIcons.SizesOf: name validation ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SizesOf_ThrowsOnBadName(string? name)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() =>
            FluentIcons.SizesOf(name!));
        Assert.Equal("name", ex.ParamName);
    }

    // --- FluentIcons.SizesOf: style validation ---

    [Fact]
    public void SizesOf_ThrowsOnUndefinedStyle()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.SizesOf("Home", (FluentIconStyle)99));
        Assert.Equal("style", ex.ParamName);
    }

    // --- FluentIcons.WithStyle: style validation ---

    [Fact]
    public void WithStyle_ThrowsOnNullIcon()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            FluentIcons.WithStyle(null!, FluentIconStyle.Filled));
        Assert.Equal("icon", ex.ParamName);
    }

    [Fact]
    public void WithStyle_ThrowsOnUndefinedStyle()
    {
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.WithStyle(icon, (FluentIconStyle)99));
        Assert.Equal("style", ex.ParamName);
    }

    // --- FluentIcons.WithSize: size validation ---

    [Fact]
    public void WithSize_ThrowsOnNullIcon()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            FluentIcons.WithSize(null!, 24));
        Assert.Equal("icon", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WithSize_ThrowsOnZeroOrNegativeSize(int size)
    {
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIcons.WithSize(icon, size));
        Assert.Equal("size", ex.ParamName);
    }

    // --- FluentIconRegistry.Register: null validation ---

    [Fact]
    public void Registry_Register_ThrowsOnNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            FluentIconRegistry.Register(null!));
        Assert.Equal("icon", ex.ParamName);
    }

    // --- FluentIconRegistry.TryGet: name validation ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Registry_TryGet_ThrowsOnBadName(string? name)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() =>
            FluentIconRegistry.TryGet(name!, FluentIconStyle.Regular, 24, out _));
        Assert.Equal("name", ex.ParamName);
    }

    // --- FluentIconRegistry.SizesFor: name validation ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Registry_SizesFor_ThrowsOnBadName(string? name)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() =>
            FluentIconRegistry.SizesFor(name!));
        Assert.Equal("name", ex.ParamName);
    }

    // --- Positive: valid arguments pass the guards (any failure is a lookup miss, not an argument exception) ---

    [Fact]
    public void Get_ValidArgs_PassesGuards()
    {
        var ex = Record.Exception(() => FluentIcons.Get("Home", FluentIconStyle.Regular, 24));
        Assert.False(ex is ArgumentException, $"Valid arguments were rejected: {ex}");
    }

    [Fact]
    public void TryGet_ValidArgs_PassesGuards()
    {
        var ex = Record.Exception(() => FluentIcons.TryGet("Home", FluentIconStyle.Filled, 0, out _));
        Assert.False(ex is ArgumentException, $"Valid arguments were rejected: {ex}");
    }

    [Fact]
    public void SizesOf_ValidArgs_PassesGuards()
    {
        var ex = Record.Exception(() => FluentIcons.SizesOf("Home", FluentIconStyle.Regular));
        Assert.False(ex is ArgumentException, $"Valid arguments were rejected: {ex}");
    }

    [Fact]
    public void WithStyle_ValidArgs_PassesGuards()
    {
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());
        Assert.Throws<NotImplementedException>(() =>
            FluentIcons.WithStyle(icon, FluentIconStyle.Filled));
    }

    [Fact]
    public void WithSize_ValidArgs_PassesGuards()
    {
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());
        Assert.Throws<NotImplementedException>(() =>
            FluentIcons.WithSize(icon, 16));
    }

    [Fact]
    public void Registry_Register_ValidArgs_PassesGuards()
    {
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());
        try
        {
            var ex = Record.Exception(() => FluentIconRegistry.Register(icon));
            Assert.Null(ex);
            Assert.True(Registry.TryGet("Test", FluentIconStyle.Regular, 24, out var found));
            Assert.Same(icon, found);
        }
        finally
        {
            Registry.Clear();
        }
    }

    [Fact]
    public void Registry_TryGet_ValidArgs_PassesGuards()
    {
        try
        {
            Assert.False(FluentIconRegistry.TryGet("Home", FluentIconStyle.Regular, 24, out _));
        }
        finally
        {
            Registry.Clear();
        }
    }

    [Fact]
    public void Registry_SizesFor_ValidArgs_PassesGuards()
    {
        try
        {
            var sizes = FluentIconRegistry.SizesFor("Home");
            Assert.Empty(sizes);
        }
        finally
        {
            Registry.Clear();
        }
    }
}
