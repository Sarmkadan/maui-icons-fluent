namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// Thread-safe LRU cache of encoded PNG bytes keyed by icon and render parameters.
/// A capacity of <c>0</c> disables caching: <see cref="TryGet"/> always misses and <see cref="Set"/> does nothing.
/// </summary>
public sealed class FluentIconRenderCache
{
    private readonly object _gate = new();
    private readonly Dictionary<RenderKey, LinkedListNode<(RenderKey Key, byte[] Png)>> _map = new();
    private readonly LinkedList<(RenderKey Key, byte[] Png)> _order = new();
    private readonly int _capacity;
    private long _hitCount;
    private long _missCount;

    /// <summary>
    /// Initializes a new cache that holds at most <paramref name="capacity"/> rendered images.
    /// </summary>
    /// <param name="capacity">Maximum number of entries; <c>0</c> disables caching.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is negative.</exception>
    public FluentIconRenderCache(int capacity)
    {
        if (capacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be zero or greater.");
        }

        _capacity = capacity;
    }

    /// <summary>Maximum number of entries the cache holds before evicting the least recently used one.</summary>
    public int Capacity => _capacity;

    /// <summary>Number of entries currently held.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _map.Count;
            }
        }
    }

    /// <summary>Number of successful <see cref="TryGet"/> lookups since the cache was created.</summary>
    public long HitCount
    {
        get
        {
            lock (_gate)
            {
                return _hitCount;
            }
        }
    }

    /// <summary>Number of failed <see cref="TryGet"/> lookups since the cache was created. Lookups on a disabled cache are not counted.</summary>
    public long MissCount
    {
        get
        {
            lock (_gate)
            {
                return _missCount;
            }
        }
    }

    /// <summary>
    /// Looks up the PNG bytes rendered for an icon and request. A hit makes the entry the most recently used one.
    /// </summary>
    /// <param name="icon">The icon that was rendered.</param>
    /// <param name="request">The render parameters used.</param>
    /// <param name="png">When this method returns <c>true</c>, the cached PNG bytes; otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if an entry was found; otherwise <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> is <see langword="null"/>.</exception>
    public bool TryGet(FluentIcon icon, FluentIconRenderRequest request, out byte[]? png)
    {
        ArgumentNullException.ThrowIfNull(icon);

        if (_capacity == 0)
        {
            png = null;
            return false;
        }

        var key = RenderKey.From(icon, request);
        lock (_gate)
        {
            if (_map.TryGetValue(key, out var node))
            {
                _order.Remove(node);
                _order.AddFirst(node);
                _hitCount++;
                png = node.Value.Png;
                return true;
            }

            _missCount++;
            png = null;
            return false;
        }
    }

    /// <summary>
    /// Stores the PNG bytes rendered for an icon and request, replacing any existing entry for the same key.
    /// Evicts the least recently used entries when the cache exceeds its capacity.
    /// </summary>
    /// <param name="icon">The icon that was rendered.</param>
    /// <param name="request">The render parameters used.</param>
    /// <param name="png">The encoded PNG bytes. The cache keeps a reference and does not copy them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> or <paramref name="png"/> is <see langword="null"/>.</exception>
    public void Set(FluentIcon icon, FluentIconRenderRequest request, byte[] png)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(png);

        if (_capacity == 0)
        {
            return;
        }

        var key = RenderKey.From(icon, request);
        lock (_gate)
        {
            if (_map.TryGetValue(key, out var existing))
            {
                existing.Value = (key, png);
                _order.Remove(existing);
                _order.AddFirst(existing);
                return;
            }

            var node = _order.AddFirst((key, png));
            _map[key] = node;

            while (_map.Count > _capacity)
            {
                var oldest = _order.Last!;
                _order.RemoveLast();
                _map.Remove(oldest.Value.Key);
            }
        }
    }

    /// <summary>
    /// Removes every entry. The hit and miss counters are kept.
    /// </summary>
    public void Clear()
    {
        lock (_gate)
        {
            _map.Clear();
            _order.Clear();
        }
    }

    /// <summary>
    /// Identifies one rendered image: every input that changes the encoded output.
    /// Names are compared case-insensitively, as <see cref="FluentIcon.Equals(FluentIcon?)"/> does, so icons that
    /// compare equal share an entry. The comparison is done in place rather than by lower-casing the name in
    /// <see cref="From"/>, which would allocate a string on every lookup.
    /// </summary>
    internal readonly record struct RenderKey(string Name, FluentIconStyle Style, int Size, double RequestSize, uint Color, double Scale)
    {
        /// <summary>
        /// Builds the key for an icon and request.
        /// </summary>
        public static RenderKey From(FluentIcon icon, FluentIconRenderRequest request) =>
            new(icon.Name, icon.Style, icon.Size, request.Size, request.Color, request.Scale);

        /// <summary>
        /// Compares every field, with <see cref="Name"/> compared using <see cref="StringComparer.OrdinalIgnoreCase"/>.
        /// </summary>
        public bool Equals(RenderKey other) =>
            StringComparer.OrdinalIgnoreCase.Equals(Name, other.Name)
            && Style == other.Style
            && Size == other.Size
            && RequestSize == other.RequestSize
            && Color == other.Color
            && Scale == other.Scale;

        /// <inheritdoc />
        public override int GetHashCode() =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Name), Style, Size, RequestSize, Color, Scale);
    }
}
