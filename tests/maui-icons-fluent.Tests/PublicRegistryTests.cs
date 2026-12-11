using MauiIcons.Fluent;
using MauiIcons.Fluent.Internal;
using Registry = MauiIcons.Fluent.Internal.FluentIconRegistry;

namespace MauiIcons.Fluent.Tests;

[Collection("Registry")]
public class PublicRegistryTests : IDisposable
{
    public void Dispose()
    {
        Registry.Clear();
    }

    private static FluentIcon Make(string name, FluentIconStyle style, int size)
    {
        var pathData = new FluentIconPathWriter()
            .MoveTo(0, 0)
            .LineTo(size, 0)
            .LineTo(size, size)
            .LineTo(0, size)
            .Close()
            .ToArray();
        return new FluentIcon(name, style, size, pathData);
    }

    [Fact]
    public void Register_ThenFluentIconsGetFindsIt()
    {
        var icon = Make("MyLogo", FluentIconStyle.Regular, 24);

        FluentIconRegistry.Register(icon);

        Assert.Same(icon, FluentIcons.Get("mylogo"));
    }

    [Fact]
    public void TryGet_ExactOnly_NoFallback()
    {
        FluentIconRegistry.Register(Make("MyLogo", FluentIconStyle.Regular, 24));

        var found = FluentIconRegistry.TryGet("MyLogo", FluentIconStyle.Regular, 20, out var icon);

        Assert.False(found);
        Assert.Null(icon);
    }

    [Fact]
    public void SizesFor_ReturnsAscending()
    {
        FluentIconRegistry.Register(Make("MyLogo", FluentIconStyle.Regular, 48));
        FluentIconRegistry.Register(Make("MyLogo", FluentIconStyle.Regular, 16));

        var sizes = FluentIconRegistry.SizesFor("MyLogo", FluentIconStyle.Regular);

        Assert.Equal(new[] { 16, 48 }, sizes);
    }

    [Fact]
    public void TryGet_UndefinedStyle_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            FluentIconRegistry.TryGet("MyLogo", (FluentIconStyle)99, 24, out _));
        Assert.Equal("style", ex.ParamName);
    }
}
