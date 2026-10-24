using MauiIcons.Fluent;
using MauiIcons.Fluent.Internal;
using Registry = MauiIcons.Fluent.Internal.FluentIconRegistry;

namespace MauiIcons.Fluent.Tests;

/// <summary>
/// Serialises every test that touches the process-wide <see cref="Registry"/> so they never interleave.
/// </summary>
[CollectionDefinition("Registry", DisableParallelization = true)]
public sealed class RegistryCollection;

[Collection("Registry")]
public class FluentIconsLookupTests : IDisposable
{
    public FluentIconsLookupTests()
    {
        Registry.Clear();

        Registry.Register(Make("Home", FluentIconStyle.Regular, 16));
        Registry.Register(Make("Home", FluentIconStyle.Regular, 20));
        Registry.Register(Make("Home", FluentIconStyle.Regular, 24));
        Registry.Register(Make("Home", FluentIconStyle.Regular, 28));
        Registry.Register(Make("Home", FluentIconStyle.Filled, 24));
        Registry.Register(Make("Add", FluentIconStyle.Regular, 24));
        Registry.Register(Make("add", FluentIconStyle.Filled, 20));
    }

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
    public void Get_IsCaseInsensitiveAndDefaultsToSize24()
    {
        var icon = FluentIcons.Get("home");

        Assert.Equal(24, icon.Size);
        Assert.Equal(FluentIconStyle.Regular, icon.Style);
    }

    [Fact]
    public void Get_SizeZeroResolvesTo24()
    {
        var icon = FluentIcons.Get("Home", FluentIconStyle.Regular, 0);

        Assert.Equal(24, icon.Size);
    }

    [Fact]
    public void Get_FallsBackToNearestSize()
    {
        var icon = FluentIcons.Get("Home", FluentIconStyle.Regular, 18);

        Assert.Equal(20, icon.Size);
    }

    [Fact]
    public void Get_TieBetweenSizesPrefersLarger()
    {
        var icon = FluentIcons.Get("Home", FluentIconStyle.Regular, 26);

        Assert.Equal(28, icon.Size);
    }

    [Fact]
    public void Get_UnknownNameThrowsWithNameInMessage()
    {
        var ex = Assert.Throws<KeyNotFoundException>(() => FluentIcons.Get("Missing"));

        Assert.Contains("Missing", ex.Message);
    }

    [Fact]
    public void Get_FallsBackAcrossSizesWithinStyleWithoutThrowing()
    {
        // Only Filled 24 is registered for Home; a Filled request at 16 must resolve to it, not throw.
        var icon = FluentIcons.Get("Home", FluentIconStyle.Filled, 16);

        Assert.Equal(24, icon.Size);
        Assert.Equal(FluentIconStyle.Filled, icon.Style);
    }

    [Fact]
    public void TryGet_ReturnsFalseAndNullForUnknownName()
    {
        var found = FluentIcons.TryGet("nope", FluentIconStyle.Regular, 24, out var icon);

        Assert.False(found);
        Assert.Null(icon);
    }

    [Fact]
    public void Count_ReflectsDistinctNameStyleSizeCombinations()
    {
        Assert.Equal(7, FluentIcons.Count);
    }

    [Fact]
    public void Names_AreDistinctCaseInsensitiveAndAscending()
    {
        Assert.Equal(new[] { "Add", "Home" }, FluentIcons.Names());
    }

    [Fact]
    public void All_IsOrderedByNameStyleThenSize()
    {
        var all = FluentIcons.All().Select(i => $"{i.Name}/{i.Style}/{i.Size}").ToArray();

        Assert.Equal(
            new[]
            {
                "Add/Regular/24",
                "add/Filled/20",
                "Home/Regular/16",
                "Home/Regular/20",
                "Home/Regular/24",
                "Home/Regular/28",
                "Home/Filled/24",
            },
            all);
    }

    [Fact]
    public void SizesOf_ReturnsAllRegisteredSizesAscending()
    {
        var sizes = FluentIcons.SizesOf("Home", FluentIconStyle.Regular);

        Assert.Equal(new[] { 16, 20, 24, 28 }, sizes);
    }

    [Fact]
    public void Register_SameKeyTwiceReplacesIconWithoutChangingCount()
    {
        var replacement = Make("Home", FluentIconStyle.Regular, 24);
        var countBefore = FluentIcons.Count;

        Registry.Register(replacement);

        Assert.Equal(countBefore, FluentIcons.Count);
        Assert.Same(replacement, FluentIcons.Get("home", FluentIconStyle.Regular, 24));
    }
}
