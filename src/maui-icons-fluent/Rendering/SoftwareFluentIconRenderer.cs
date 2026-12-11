namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// A platform-independent CPU renderer. It flattens the icon geometry, rasterises it in managed code and
/// encodes the result as a PNG. It is the default when <see cref="FluentIconOptions.Renderer"/> is
/// <see langword="null"/> and is used by unit tests.
/// </summary>
public sealed class SoftwareFluentIconRenderer : IFluentIconRenderer
{
    private const int BytesPerPixel = 4;

    /// <inheritdoc />
    /// <remarks>
    /// The work is synchronous; the returned task is already completed. Invalid arguments and malformed path data
    /// throw synchronously.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The request fails <see cref="FluentIconRenderRequest.Validate"/>.</exception>
    public Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(icon);
        request.Validate();

        int pixelSize = (int)Math.Ceiling(request.Size * request.Scale);
        float geometryScale = (float)pixelSize / icon.Size;
        var (colorA, colorR, colorG, colorB) = UnpackArgb(request.Color);

        cancellationToken.ThrowIfCancellationRequested();

        var polygons = PathFlattener.Flatten(icon.GetCommands(), geometryScale);
        byte[] coverage = ScanlineRasterizer.FillNonZero(polygons, pixelSize, pixelSize);

        cancellationToken.ThrowIfCancellationRequested();

        // Straight (non-premultiplied) alpha: the colour is constant, only the alpha channel follows the coverage.
        var rgba = new byte[coverage.Length * BytesPerPixel];
        for (int i = 0; i < coverage.Length; i++)
        {
            int offset = i * BytesPerPixel;
            rgba[offset] = colorR;
            rgba[offset + 1] = colorG;
            rgba[offset + 2] = colorB;
            rgba[offset + 3] = ScaleAlpha(colorA, coverage[i]);
        }

        var stream = new MemoryStream();
        PngEncoder.Encode(stream, rgba, pixelSize, pixelSize);
        stream.Position = 0;

        return Task.FromResult<Stream>(stream);
    }

    internal static (byte A, byte R, byte G, byte B) UnpackArgb(uint color) =>
        ((byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8), (byte)color);

    /// <summary>
    /// Multiplies a colour alpha by a coverage value, both in 0..255, rounding half up to the nearest level.
    /// Full coverage returns <paramref name="alpha"/> unchanged; zero coverage returns 0.
    /// </summary>
    internal static byte ScaleAlpha(byte alpha, byte coverage) =>
        (byte)((alpha * coverage + 127) / 255);
}
