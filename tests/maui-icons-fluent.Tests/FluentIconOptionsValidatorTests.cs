using MauiIcons.Fluent;

namespace MauiIcons.Fluent.Tests;

public class FluentIconOptionsValidatorTests
{
    private sealed class FakeRenderer : IFluentIconRenderer
    {
        public Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream>(new MemoryStream());
    }

    [Fact]
    public void DefaultOptions_AreValid()
    {
        Assert.Empty(FluentIconOptionsValidator.Validate(new FluentIconOptions()));
    }

    [Fact]
    public void DefaultOptions_ThrowIfInvalid_DoesNotThrow()
    {
        FluentIconOptionsValidator.ThrowIfInvalid(new FluentIconOptions());
    }

    [Fact]
    public void Validate_NullOptions_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FluentIconOptionsValidator.Validate(null!));
    }

    [Fact]
    public void Validate_UndefinedStyle_ReportsDefaultStyle()
    {
        var options = new FluentIconOptions { DefaultStyle = (FluentIconStyle)99 };

        string message = Assert.Single(FluentIconOptionsValidator.Validate(options));
        Assert.Contains("DefaultStyle", message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    [InlineData(-24)]
    public void Validate_InvalidSize_ReportsDefaultSizeAndListsValidSizes(int size)
    {
        var options = new FluentIconOptions { DefaultSize = size };

        string message = Assert.Single(FluentIconOptionsValidator.Validate(options));
        Assert.Contains("DefaultSize", message);
        Assert.Contains("16, 20, 24, 28, 32, 48", message);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Validate_OutOfRangeCacheCapacity_ReportsCacheCapacity(int capacity)
    {
        var options = new FluentIconOptions { CacheCapacity = capacity };

        string message = Assert.Single(FluentIconOptionsValidator.Validate(options));
        Assert.Contains("CacheCapacity", message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10000)]
    public void Validate_CacheCapacityAtBoundaries_IsValid(int capacity)
    {
        var options = new FluentIconOptions { CacheCapacity = capacity };

        Assert.Empty(FluentIconOptionsValidator.Validate(options));
    }

    [Fact]
    public void Validate_TransparentDefaultColor_ReportsDefaultColor()
    {
        var options = new FluentIconOptions { DefaultColor = 0x00FF0000 };

        string message = Assert.Single(FluentIconOptionsValidator.Validate(options));
        Assert.Contains("DefaultColor", message);
    }

    [Fact]
    public void Validate_NullRenderer_IsValid()
    {
        var options = new FluentIconOptions { Renderer = null };

        Assert.Empty(FluentIconOptionsValidator.Validate(options));
    }

    [Fact]
    public void Validate_MultipleViolations_ReportsEveryProblem()
    {
        var options = new FluentIconOptions
        {
            DefaultStyle = (FluentIconStyle)(-1),
            DefaultSize = 25,
            CacheCapacity = -5,
            DefaultColor = 0x00000000,
        };

        IReadOnlyList<string> problems = FluentIconOptionsValidator.Validate(options);

        Assert.Equal(4, problems.Count);
        Assert.Single(problems, p => p.Contains("DefaultStyle"));
        Assert.Single(problems, p => p.Contains("DefaultSize"));
        Assert.Single(problems, p => p.Contains("CacheCapacity"));
        Assert.Single(problems, p => p.Contains("DefaultColor"));
    }

    [Fact]
    public void ThrowIfInvalid_MultipleViolations_MessageContainsEveryPropertyName()
    {
        var options = new FluentIconOptions
        {
            DefaultStyle = (FluentIconStyle)(-1),
            DefaultSize = 25,
            CacheCapacity = -5,
            DefaultColor = 0x00000000,
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => FluentIconOptionsValidator.ThrowIfInvalid(options));

        Assert.Contains("DefaultStyle", exception.Message);
        Assert.Contains("DefaultSize", exception.Message);
        Assert.Contains("CacheCapacity", exception.Message);
        Assert.Contains("DefaultColor", exception.Message);
        Assert.Equal(string.Join("; ", FluentIconOptionsValidator.Validate(options)), exception.Message);
    }

    [Fact]
    public void Clone_CopiesAllValues_AndIsIndependent()
    {
        IFluentIconRenderer renderer = new FakeRenderer();
        var original = new FluentIconOptions
        {
            DefaultStyle = FluentIconStyle.Filled,
            DefaultSize = 32,
            DefaultColor = 0x80112233,
            CacheCapacity = 64,
            Renderer = renderer,
        };

        FluentIconOptions clone = original.Clone();
        clone.DefaultSize = 48;

        Assert.NotSame(original, clone);
        Assert.Equal(FluentIconStyle.Filled, clone.DefaultStyle);
        Assert.Equal(32, original.DefaultSize);
        Assert.Equal(0x80112233u, clone.DefaultColor);
        Assert.Equal(64, clone.CacheCapacity);
        Assert.Same(renderer, clone.Renderer);
    }
}
