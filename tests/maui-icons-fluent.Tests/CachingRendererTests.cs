using MauiIcons.Fluent.Internal;
using MauiIcons.Fluent.Rendering;

namespace MauiIcons.Fluent.Tests;

public class CachingRendererTests
{
    private const uint Red = 0xFFFF0000;
    private const uint Blue = 0xFF0000FF;

    private static readonly FluentIconRenderRequest Request = new(24, Red, 1.0);

    private static FluentIcon Icon(string name = "Square", FluentIconStyle style = FluentIconStyle.Filled)
    {
        byte[] path = new FluentIconPathWriter()
            .MoveTo(4, 4)
            .LineTo(20, 4)
            .LineTo(20, 20)
            .LineTo(4, 20)
            .Close()
            .ToArray();

        return new FluentIcon(name, style, 24, path);
    }

    private static async Task<byte[]> ReadBytesAsync(Stream stream)
    {
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static async Task AssertRendersSeparatelyAsync(
        FluentIcon firstIcon, FluentIconRenderRequest firstRequest,
        FluentIcon secondIcon, FluentIconRenderRequest secondRequest)
    {
        var inner = new CountingRenderer();
        var renderer = new CachingFluentIconRenderer(inner, capacity: 8);

        using (await renderer.RenderAsync(firstIcon, firstRequest)) { }
        using (await renderer.RenderAsync(secondIcon, secondRequest)) { }

        Assert.Equal(2, inner.Calls);
        Assert.Equal(2, renderer.Cache.Count);
    }

    /// <summary>Counts calls and returns a few bytes derived from the request, so equal inputs give equal output.</summary>
    private sealed class CountingRenderer : IFluentIconRenderer
    {
        private int _calls;

        public int Calls => _calls;

        public Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);

            byte[] bytes =
            [
                (byte)icon.Name[0],
                (byte)(request.Color >> 16),
                (byte)(request.Color >> 8),
                (byte)request.Color,
                (byte)request.Size,
                (byte)(request.Scale * 10),
            ];

            return Task.FromResult<Stream>(new MemoryStream(bytes));
        }
    }

    [Fact]
    public async Task ZeroCapacity_NeverStoresAndAlwaysCallsInner()
    {
        var icon = Icon();
        var cache = new FluentIconRenderCache(0);

        cache.Set(icon, Request, [1, 2, 3]);

        Assert.False(cache.TryGet(icon, Request, out _));
        Assert.Equal(0, cache.Count);

        var inner = new CountingRenderer();
        var renderer = new CachingFluentIconRenderer(inner, capacity: 0);

        using (await renderer.RenderAsync(icon, Request)) { }
        using (await renderer.RenderAsync(icon, Request)) { }

        Assert.Equal(2, inner.Calls);
        Assert.Equal(0, renderer.Cache.Count);
    }

    [Fact]
    public async Task SameIconAndRequest_CallsInnerOnceAndReturnsEqualBytes()
    {
        var inner = new CountingRenderer();
        var renderer = new CachingFluentIconRenderer(inner, capacity: 4);

        byte[] first = await ReadBytesAsync(await renderer.RenderAsync(Icon(), Request));
        byte[] second = await ReadBytesAsync(await renderer.RenderAsync(Icon(), Request));

        Assert.Equal(1, inner.Calls);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task DifferentColor_CausesSeparateInnerCall()
    {
        await AssertRendersSeparatelyAsync(
            Icon(), Request,
            Icon(), Request with { Color = Blue });
    }

    [Fact]
    public async Task DifferentScale_CausesSeparateInnerCall()
    {
        await AssertRendersSeparatelyAsync(
            Icon(), Request,
            Icon(), Request with { Scale = 2.0 });
    }

    [Fact]
    public async Task DifferentSize_CausesSeparateInnerCall()
    {
        await AssertRendersSeparatelyAsync(
            Icon(), Request,
            Icon(), Request with { Size = 48 });
    }

    [Fact]
    public async Task DifferentIconName_CausesSeparateInnerCall()
    {
        await AssertRendersSeparatelyAsync(
            Icon("Square"), Request,
            Icon("Circle"), Request);
    }

    [Fact]
    public async Task DifferentStyle_SameName_DoesNotShare()
    {
        await AssertRendersSeparatelyAsync(
            Icon("Home", FluentIconStyle.Regular), Request,
            Icon("Home", FluentIconStyle.Filled), Request);
    }

    [Fact]
    public void NameDifferingOnlyInCase_SharesCacheEntry()
    {
        var cache = new FluentIconRenderCache(4);
        byte[] png = [1, 2, 3];

        cache.Set(Icon("Home"), Request, png);

        Assert.True(cache.TryGet(Icon("HOME"), Request, out byte[]? hit));
        Assert.Same(png, hit);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void LeastRecentlyUsedEntry_IsEvictedFirst()
    {
        var a = Icon("A");
        var b = Icon("B");
        var c = Icon("C");
        var cache = new FluentIconRenderCache(2);

        cache.Set(a, Request, [1]);
        cache.Set(b, Request, [2]);

        // Touch A so that B becomes the least recently used entry.
        Assert.True(cache.TryGet(a, Request, out _));

        cache.Set(c, Request, [3]);

        Assert.False(cache.TryGet(b, Request, out _));
        Assert.True(cache.TryGet(a, Request, out _));
        Assert.True(cache.TryGet(c, Request, out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public async Task CacheHit_ReturnsReadOnlyStreamWithCachedBytes()
    {
        var renderer = new CachingFluentIconRenderer(new CountingRenderer(), capacity: 4);

        byte[] expected = await ReadBytesAsync(await renderer.RenderAsync(Icon(), Request));

        using Stream hit = await renderer.RenderAsync(Icon(), Request);

        Assert.False(hit.CanWrite);
        Assert.Equal(expected, await ReadBytesAsync(hit));
    }

    [Fact]
    public async Task HitAndMissCounters_ReportOneEachAfterTwoIdenticalRenders()
    {
        var renderer = new CachingFluentIconRenderer(new CountingRenderer(), capacity: 4);

        using (await renderer.RenderAsync(Icon(), Request)) { }
        using (await renderer.RenderAsync(Icon(), Request)) { }

        Assert.Equal(1, renderer.Cache.HitCount);
        Assert.Equal(1, renderer.Cache.MissCount);
    }

    [Fact]
    public async Task Clear_EmptiesCacheAndNextRenderCallsInnerAgain()
    {
        var inner = new CountingRenderer();
        var renderer = new CachingFluentIconRenderer(inner, capacity: 4);

        using (await renderer.RenderAsync(Icon(), Request)) { }
        Assert.Equal(1, renderer.Cache.Count);

        renderer.Cache.Clear();
        Assert.Equal(0, renderer.Cache.Count);

        using (await renderer.RenderAsync(Icon(), Request)) { }

        Assert.Equal(2, inner.Calls);
        Assert.Equal(1, renderer.Cache.Count);
    }

    [Fact]
    public async Task ParallelRenders_DoNotThrowAndRespectCapacity()
    {
        var inner = new CountingRenderer();
        var renderer = new CachingFluentIconRenderer(inner, capacity: 4);
        var icon = Icon();
        FluentIconRenderRequest[] requests =
        [
            new(16, Red, 1.0),
            new(24, Red, 1.0),
            new(32, Red, 1.0),
            new(24, Blue, 2.0),
        ];

        await Task.WhenAll(Enumerable.Range(0, 32).Select(i => Task.Run(async () =>
        {
            using Stream stream = await renderer.RenderAsync(icon, requests[i % requests.Length]);
            await ReadBytesAsync(stream);
        })));

        Assert.True(renderer.Cache.Count <= 4);
    }
}
