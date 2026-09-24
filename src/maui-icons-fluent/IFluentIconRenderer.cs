namespace MauiIcons.Fluent;

/// <summary>
/// Converts a <see cref="FluentIcon"/> into a platform drawable.
/// Implementations exist per MAUI platform (Android, iOS/MacCatalyst, Windows)
/// and are resolved through <see cref="FluentIconOptions"/>.
/// </summary>
public interface IFluentIconRenderer
{
    /// <summary>
    /// Renders the icon into a platform image source.
    /// </summary>
    /// <param name="icon">Icon to render.</param>
    /// <param name="request">Target size, color and scale.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A stream containing an encoded PNG image at the requested scale.</returns>
    Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Parameters for a single icon render.
/// </summary>
/// <param name="Size">Target size in device-independent units.</param>
/// <param name="Color">ARGB color packed as 0xAARRGGBB.</param>
/// <param name="Scale">Device pixel density multiplier (1.0, 2.0, 3.0 ...).</param>
public readonly record struct FluentIconRenderRequest(double Size, uint Color, double Scale = 1.0);
