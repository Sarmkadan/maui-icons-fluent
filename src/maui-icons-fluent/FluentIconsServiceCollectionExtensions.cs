using MauiIcons.Fluent.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace MauiIcons.Fluent;

/// <summary>
/// Registers the Fluent icon pack with an <see cref="IServiceCollection"/>.
/// </summary>
public static class FluentIconsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="FluentIconOptions"/>, <see cref="IFluentIconRenderer"/> and <see cref="FluentIconRenderCache"/>
    /// to the container. Registrations use <c>TryAdd</c>, so a renderer or cache registered before this call wins.
    /// </summary>
    /// <remarks>
    /// The renderer is built on first resolution from the configured options. It is the
    /// <see cref="FluentIconOptions.Renderer"/> when set, otherwise a <see cref="SoftwareFluentIconRenderer"/>, wrapped in a
    /// <see cref="CachingFluentIconRenderer"/> when <see cref="FluentIconOptions.CacheCapacity"/> is greater than zero.
    /// Invalid options make that first resolution throw <see cref="InvalidOperationException"/>.
    /// <para>
    /// MAUI usage, in <c>MauiProgram.cs</c>:
    /// <code>
    /// builder.Services.AddFluentIcons(o => o.DefaultColor = 0xFF1F1F1F);
    /// </code>
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to add the registrations to.</param>
    /// <param name="configure">Optional callback that sets the <see cref="FluentIconOptions"/> values.</param>
    /// <returns>The same <paramref name="services"/> instance, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddFluentIcons(this IServiceCollection services, Action<FluentIconOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Configure<FluentIconOptions>(configure ?? (_ => { }));

        services.TryAddSingleton<IFluentIconRenderer>(serviceProvider =>
        {
            FluentIconOptions options = serviceProvider.GetRequiredService<IOptions<FluentIconOptions>>().Value;
            FluentIconOptionsValidator.ThrowIfInvalid(options);

            if (options.Renderer is CachingFluentIconRenderer customCaching)
            {
                return customCaching;
            }

            IFluentIconRenderer inner = options.Renderer ?? new SoftwareFluentIconRenderer();
            return options.CacheCapacity > 0
                ? new CachingFluentIconRenderer(inner, options.CacheCapacity)
                : inner;
        });

        services.TryAddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<IFluentIconRenderer>() is CachingFluentIconRenderer caching
                ? caching.Cache
                : new FluentIconRenderCache(0));

        return services;
    }
}
