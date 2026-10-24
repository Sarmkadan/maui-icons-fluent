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
public readonly record struct FluentIconRenderRequest(double Size, uint Color, double Scale = 1.0)
{
    /// <summary>
    /// Largest allowed width or height of a rendered image, in pixels.
    /// </summary>
    public const double MaxPixelSize = 4096;

    /// <summary>
    /// Gets a value indicating whether <see cref="Validate"/> would accept this request.
    /// </summary>
    public bool IsValid =>
        Size > 0 && double.IsFinite(Size) &&
        Scale > 0 && double.IsFinite(Scale) &&
        Size * Scale <= MaxPixelSize;

    /// <summary>
    /// Checks that the request can be rendered.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="Size"/> or <see cref="Scale"/> is not a positive finite number, or <c>Size * Scale</c>
    /// exceeds <see cref="MaxPixelSize"/>. The parameter name is <c>Size</c> for the last case.
    /// </exception>
    public void Validate()
    {
        if (!double.IsFinite(Size) || Size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Size), Size, "Size must be a positive finite number.");
        }

        if (!double.IsFinite(Scale) || Scale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Scale), Scale, "Scale must be a positive finite number.");
        }

        if (Size * Scale > MaxPixelSize)
        {
            throw new ArgumentOutOfRangeException(nameof(Size), Size, $"Size * Scale must not exceed {MaxPixelSize} pixels.");
        }
    }
}
