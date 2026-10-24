namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// Decorator that serves repeated renders of the same icon from a <see cref="FluentIconRenderCache"/>.
/// The wrapped renderer is called only on a cache miss; its output is stored as encoded PNG bytes.
/// </summary>
/// <remarks>
/// Every stream handed out, cached or freshly rendered, is read-only and does not expose the underlying buffer,
/// so callers cannot modify the cached bytes.
/// </remarks>
public sealed class CachingFluentIconRenderer : IFluentIconRenderer
{
    /// <summary>
    /// Initializes a new decorator that wraps <paramref name="inner"/> and stores results in <paramref name="cache"/>.
    /// </summary>
    /// <param name="inner">The renderer to call on a cache miss.</param>
    /// <param name="cache">The cache that holds the encoded PNG bytes.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="cache"/> is <see langword="null"/>.</exception>
    public CachingFluentIconRenderer(IFluentIconRenderer inner, FluentIconRenderCache cache)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(cache);

        Inner = inner;
        Cache = cache;
    }

    /// <summary>
    /// Initializes a new decorator that wraps <paramref name="inner"/> with its own cache of the given capacity.
    /// </summary>
    /// <param name="inner">The renderer to call on a cache miss.</param>
    /// <param name="capacity">Maximum number of rendered images to keep; <c>0</c> disables caching.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is negative.</exception>
    public CachingFluentIconRenderer(IFluentIconRenderer inner, int capacity)
        : this(inner, new FluentIconRenderCache(capacity))
    {
    }

    /// <summary>The cache that stores the encoded PNG bytes.</summary>
    public FluentIconRenderCache Cache { get; }

    /// <summary>The renderer that produces images on a cache miss.</summary>
    public IFluentIconRenderer Inner { get; }

    /// <inheritdoc />
    /// <remarks>
    /// A cache hit returns without calling <see cref="Inner"/>. A miss renders through <see cref="Inner"/>,
    /// copies the result into a byte array, disposes the inner stream and stores the bytes in <see cref="Cache"/>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> is <see langword="null"/>.</exception>
    public async Task<Stream> RenderAsync(FluentIcon icon, FluentIconRenderRequest request, CancellationToken cancellationToken = default)
    {
        if (Cache.TryGet(icon, request, out var cached))
        {
            return CreateReadOnlyStream(cached!);
        }

        byte[] png;
        using (var rendered = await Inner.RenderAsync(icon, request, cancellationToken).ConfigureAwait(false))
        {
            png = await ReadAllBytesAsync(rendered, cancellationToken).ConfigureAwait(false);
        }

        Cache.Set(icon, request, png);
        return CreateReadOnlyStream(png);
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (stream is MemoryStream memory)
        {
            return memory.ToArray();
        }

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return buffer.ToArray();
    }

    // publiclyVisible: false makes GetBuffer/TryGetBuffer fail, so the cached array cannot be reached through the stream.
    private static MemoryStream CreateReadOnlyStream(byte[] png) =>
        new(png, 0, png.Length, writable: false, publiclyVisible: false);
}
