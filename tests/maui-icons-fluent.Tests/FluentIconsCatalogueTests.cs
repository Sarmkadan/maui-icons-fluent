using MauiIcons.Fluent;
using MauiIcons.Fluent.Internal;
using Registry = MauiIcons.Fluent.Internal.FluentIconRegistry;

namespace MauiIcons.Fluent.Tests;

[Collection("Registry")]
public class FluentIconsCatalogueTests : IDisposable
{
    public FluentIconsCatalogueTests()
    {
        Registry.Clear();
    }

    public void Dispose()
    {
        Registry.Clear();
    }

    private static FluentIcon Icon(string name, FluentIconStyle style, int size) =>
        new(name, style, size, new FluentIconPathWriter().ToArray());

    private static void Seed()
    {
        Registry.Register(Icon("Home", FluentIconStyle.Regular, 24));
        Registry.Register(Icon("home", FluentIconStyle.Regular, 16));
        Registry.Register(Icon("Home", FluentIconStyle.Filled, 24));
        Registry.Register(Icon("Add", FluentIconStyle.Filled, 20));
        Registry.Register(Icon("Add", FluentIconStyle.Regular, 20));
    }

    [Fact]
    public void Count_ReflectsRegistry()
    {
        Assert.Equal(0, FluentIcons.Count);

        Seed();

        Assert.Equal(5, FluentIcons.Count);
    }

    [Fact]
    public void All_IsOrderedByNameIgnoreCaseThenStyleThenSize()
    {
        Seed();

        var all = FluentIcons.All().Select(i => $"{i.Name}/{i.Style}/{i.Size}").ToArray();

        Assert.Equal(
            new[] { "Add/Regular/20", "Add/Filled/20", "home/Regular/16", "Home/Regular/24", "Home/Filled/24" },
            all);
    }

    [Fact]
    public void All_ReturnsMaterialisedSnapshot()
    {
        Seed();

        var all = FluentIcons.All();
        Registry.Register(Icon("Zoom", FluentIconStyle.Regular, 24));

        Assert.IsType<FluentIcon[]>(all);
        Assert.Equal(5, all.Count());
    }

    [Fact]
    public void Names_AreDistinctAscending()
    {
        Seed();

        Assert.Equal(new[] { "Add", "Home" }, FluentIcons.Names());
    }

    [Fact]
    public void Names_KeepCasingOfFirstRegisteredIcon()
    {
        Registry.Register(Icon("settings", FluentIconStyle.Regular, 24));
        Registry.Register(Icon("Settings", FluentIconStyle.Filled, 24));

        Assert.Equal(new[] { "settings" }, FluentIcons.Names());
    }

    [Fact]
    public void WithStyle_FiltersOrderedSnapshot()
    {
        Seed();

        var filled = FluentIcons.WithStyle(FluentIconStyle.Filled).Select(i => i.Name).ToArray();

        Assert.Equal(new[] { "Add", "Home" }, filled);
    }

    [Fact]
    public void WithSize_FiltersOrderedSnapshot()
    {
        Seed();

        var at24 = FluentIcons.WithSize(24).Select(i => $"{i.Name}/{i.Style}").ToArray();

        Assert.Equal(new[] { "Home/Regular", "Home/Filled" }, at24);
    }

    [Fact]
    public void WithSize_RejectsNonPositive()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => FluentIcons.WithSize(0));
        Assert.Equal("size", ex.ParamName);
    }

    [Fact]
    public void SizesOf_ReturnsArrayOfRegisteredSizes()
    {
        Seed();

        var sizes = FluentIcons.SizesOf("HOME", FluentIconStyle.Regular);

        Assert.IsType<int[]>(sizes);
        Assert.Equal(new[] { 16, 24 }, sizes);
    }
}
