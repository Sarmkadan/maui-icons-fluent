using MauiIcons.Fluent.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace MauiIcons.Fluent.Tests;

public class ServiceCollectionExtensionsTests
{
    private sealed class FakeRenderer : IFluentIconRenderer
    {
        public Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream>(new MemoryStream());
    }

    private static ServiceProvider BuildProvider(Action<FluentIconOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddFluentIcons(configure);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddFluentIcons_NullServices_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddFluentIcons());
    }

    [Fact]
    public void AddFluentIcons_ReturnsSameCollection()
    {
        var services = new ServiceCollection();

        Assert.Same(services, services.AddFluentIcons());
    }

    [Fact]
    public void Resolve_DefaultOptions_ReturnsCachingRendererWrappingSoftwareRenderer()
    {
        using ServiceProvider provider = BuildProvider();

        var renderer = Assert.IsType<CachingFluentIconRenderer>(provider.GetRequiredService<IFluentIconRenderer>());
        Assert.IsType<SoftwareFluentIconRenderer>(renderer.Inner);
    }

    [Fact]
    public void Resolve_CacheCapacityZero_ReturnsSoftwareRendererWithoutCaching()
    {
        using ServiceProvider provider = BuildProvider(o => o.CacheCapacity = 0);

        Assert.IsType<SoftwareFluentIconRenderer>(provider.GetRequiredService<IFluentIconRenderer>());
    }

    [Fact]
    public void Resolve_CustomRenderer_UsedAsInnerOfCachingRenderer()
    {
        var custom = new FakeRenderer();
        using ServiceProvider provider = BuildProvider(o => o.Renderer = custom);

        var renderer = Assert.IsType<CachingFluentIconRenderer>(provider.GetRequiredService<IFluentIconRenderer>());
        Assert.Same(custom, renderer.Inner);
    }

    [Fact]
    public void Resolve_CustomRendererWithCacheCapacityZero_ReturnsCustomRendererDirectly()
    {
        var custom = new FakeRenderer();
        using ServiceProvider provider = BuildProvider(o =>
        {
            o.Renderer = custom;
            o.CacheCapacity = 0;
        });

        Assert.Same(custom, provider.GetRequiredService<IFluentIconRenderer>());
    }

    [Fact]
    public void Resolve_CachingRendererAsCustom_IsNotWrappedAgain()
    {
        var custom = new CachingFluentIconRenderer(new SoftwareFluentIconRenderer(), 8);
        using ServiceProvider provider = BuildProvider(o => o.Renderer = custom);

        Assert.Same(custom, provider.GetRequiredService<IFluentIconRenderer>());
    }

    [Fact]
    public void Resolve_CachingRendererAsCustom_CacheServiceIsItsCache()
    {
        var custom = new CachingFluentIconRenderer(new SoftwareFluentIconRenderer(), 8);
        using ServiceProvider provider = BuildProvider(o => o.Renderer = custom);

        FluentIconRenderCache cache = provider.GetRequiredService<FluentIconRenderCache>();
        Assert.Same(custom.Cache, cache);
        Assert.Equal(8, cache.Capacity);
    }

    [Fact]
    public void Resolve_FluentIconRenderCache_IsTheCacheOfTheCachingRenderer()
    {
        using ServiceProvider provider = BuildProvider();

        var renderer = Assert.IsType<CachingFluentIconRenderer>(provider.GetRequiredService<IFluentIconRenderer>());
        Assert.Same(renderer.Cache, provider.GetRequiredService<FluentIconRenderCache>());
    }

    [Fact]
    public void Resolve_FluentIconRenderCache_WhenCachingDisabled_IsZeroCapacity()
    {
        using ServiceProvider provider = BuildProvider(o => o.CacheCapacity = 0);

        Assert.Equal(0, provider.GetRequiredService<FluentIconRenderCache>().Capacity);
    }

    [Fact]
    public void Resolve_InvalidDefaultSize_ThrowsInvalidOperationException()
    {
        using ServiceProvider provider = BuildProvider(o => o.DefaultSize = 25);

        var exception = Assert.Throws<InvalidOperationException>(
            () => provider.GetRequiredService<IFluentIconRenderer>());
        Assert.Contains("DefaultSize", exception.Message);
    }

    [Fact]
    public void AddFluentIcons_RendererRegisteredBeforehand_WinsOverDefault()
    {
        var custom = new FakeRenderer();
        var services = new ServiceCollection();
        services.AddSingleton<IFluentIconRenderer>(custom);
        services.AddFluentIcons();
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Same(custom, provider.GetRequiredService<IFluentIconRenderer>());
    }
}
