using MauiIcons.Fluent.Internal;
using MauiIcons.Fluent.Rendering;

namespace MauiIcons.Fluent.Tests;

public class RenderingGuardTests
{
    private const uint Black = 0xFF000000;

    private static readonly byte[] ValidPath = new FluentIconPathWriter()
        .MoveTo(0, 0)
        .LineTo(10, 0)
        .LineTo(10, 10)
        .Close()
        .ToArray();

    private static readonly FluentIcon Icon = new("Triangle", FluentIconStyle.Regular, 24, ValidPath);

    // --- FluentIconRenderRequest.Validate ---

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Request_Validate_ThrowsOnNonPositiveOrNonFiniteSize(double size)
    {
        var request = new FluentIconRenderRequest(size, Black, 1.0);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(request.Validate);
        Assert.Equal("Size", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Request_Validate_ThrowsOnNonPositiveOrNonFiniteScale(double scale)
    {
        var request = new FluentIconRenderRequest(24, Black, scale);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(request.Validate);
        Assert.Equal("Scale", ex.ParamName);
    }

    [Fact]
    public void Request_Validate_ThrowsWhenPixelSizeExceedsMaximum()
    {
        var request = new FluentIconRenderRequest(2049, Black, 2.0);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(request.Validate);
        Assert.Equal("Size", ex.ParamName);
    }

    [Fact]
    public void Request_Validate_AcceptsPixelSizeAtMaximum()
    {
        var request = new FluentIconRenderRequest(FluentIconRenderRequest.MaxPixelSize, Black, 1.0);

        request.Validate();
        Assert.True(request.IsValid);
    }

    [Theory]
    [InlineData(24, 1.0, true)]
    [InlineData(0, 1.0, false)]
    [InlineData(24, 0, false)]
    [InlineData(double.NaN, 1.0, false)]
    [InlineData(24, double.PositiveInfinity, false)]
    [InlineData(4096, 1.5, false)]
    [InlineData(2048, 2.0, true)]
    public void Request_IsValid_AgreesWithValidate(double size, double scale, bool expected)
    {
        var request = new FluentIconRenderRequest(size, Black, scale);

        Assert.Equal(expected, request.IsValid);
        if (expected)
        {
            request.Validate();
        }
        else
        {
            Assert.ThrowsAny<ArgumentOutOfRangeException>(request.Validate);
        }
    }

    // --- SoftwareFluentIconRenderer.RenderAsync ---

    [Fact]
    public void SoftwareRenderer_NullIcon_ThrowsSynchronously()
    {
        var renderer = new SoftwareFluentIconRenderer();

        var ex = Assert.Throws<ArgumentNullException>(() =>
        {
            _ = renderer.RenderAsync(null!, new FluentIconRenderRequest(24, Black));
        });
        Assert.Equal("icon", ex.ParamName);
    }

    [Fact]
    public void SoftwareRenderer_InvalidSize_ThrowsSynchronously()
    {
        var renderer = new SoftwareFluentIconRenderer();

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = renderer.RenderAsync(Icon, new FluentIconRenderRequest(0, Black));
        });
        Assert.Equal("Size", ex.ParamName);
    }

    [Fact]
    public void SoftwareRenderer_InvalidScale_ThrowsSynchronously()
    {
        var renderer = new SoftwareFluentIconRenderer();

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = renderer.RenderAsync(Icon, new FluentIconRenderRequest(24, Black, double.NaN));
        });
        Assert.Equal("Scale", ex.ParamName);
    }

    // --- CachingFluentIconRenderer constructors ---

    [Fact]
    public void CachingRenderer_NullInner_ThrowsForCacheConstructor()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CachingFluentIconRenderer(null!, new FluentIconRenderCache(1)));
        Assert.Equal("inner", ex.ParamName);
    }

    [Fact]
    public void CachingRenderer_NullCache_ThrowsForCacheConstructor()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CachingFluentIconRenderer(new SoftwareFluentIconRenderer(), (FluentIconRenderCache)null!));
        Assert.Equal("cache", ex.ParamName);
    }

    [Fact]
    public void CachingRenderer_NullInner_ThrowsForCapacityConstructor()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CachingFluentIconRenderer(null!, 1));
        Assert.Equal("inner", ex.ParamName);
    }

    [Fact]
    public void CachingRenderer_NegativeCapacity_ThrowsForCapacityConstructor()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CachingFluentIconRenderer(new SoftwareFluentIconRenderer(), -1));
        Assert.Equal("capacity", ex.ParamName);
    }

    // --- FluentIconRenderCache ---

    [Fact]
    public void RenderCache_NegativeCapacity_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new FluentIconRenderCache(-1));
        Assert.Equal("capacity", ex.ParamName);
    }

    [Fact]
    public void RenderCache_SetNullPng_Throws()
    {
        var cache = new FluentIconRenderCache(4);
        var request = new FluentIconRenderRequest(24, Black);

        var ex = Assert.Throws<ArgumentNullException>(() => cache.Set(Icon, request, null!));
        Assert.Equal("png", ex.ParamName);
    }

    // --- PathFlattener.Flatten ---

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void PathFlattener_InvalidScale_Throws(float scale)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PathFlattener.Flatten(Icon.GetCommands(), scale));
        Assert.Equal("scale", ex.ParamName);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.5f)]
    [InlineData(float.NaN)]
    public void PathFlattener_InvalidTolerance_Throws(float tolerance)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PathFlattener.Flatten(Icon.GetCommands(), 1f, tolerance));
        Assert.Equal("tolerance", ex.ParamName);
    }

    // --- ScanlineRasterizer.FillNonZero ---

    [Theory]
    [InlineData(0, 4)]
    [InlineData(-3, 4)]
    public void ScanlineRasterizer_NonPositiveWidth_Throws(int width, int height)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            ScanlineRasterizer.FillNonZero([], width, height));
        Assert.Equal("width", ex.ParamName);
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(4, -3)]
    public void ScanlineRasterizer_NonPositiveHeight_Throws(int width, int height)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            ScanlineRasterizer.FillNonZero([], width, height));
        Assert.Equal("height", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(17)]
    public void ScanlineRasterizer_SubSamplesOutsideRange_Throws(int subSamples)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            ScanlineRasterizer.FillNonZero([], 4, 4, subSamples));
        Assert.Equal("subSamples", ex.ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    public void ScanlineRasterizer_SubSamplesAtBounds_Accepted(int subSamples)
    {
        var mask = ScanlineRasterizer.FillNonZero([], 4, 4, subSamples);

        Assert.Equal(16, mask.Length);
    }

    // --- PngEncoder.Encode ---

    [Fact]
    public void PngEncoder_NullOutput_Throws()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            PngEncoder.Encode(null!, new byte[4], 1, 1));
        Assert.Equal("output", ex.ParamName);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    public void PngEncoder_NonPositiveWidth_Throws(int width, int height)
    {
        using var output = new MemoryStream();

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PngEncoder.Encode(output, new byte[4], width, height));
        Assert.Equal("width", ex.ParamName);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void PngEncoder_NonPositiveHeight_Throws(int width, int height)
    {
        using var output = new MemoryStream();

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PngEncoder.Encode(output, new byte[4], width, height));
        Assert.Equal("height", ex.ParamName);
    }
}
