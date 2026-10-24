namespace MauiIcons.Fluent;

/// <summary>
/// Checks a <see cref="FluentIconOptions"/> instance for configuration mistakes.
/// </summary>
public static class FluentIconOptionsValidator
{
    /// <summary>Largest accepted value for <see cref="FluentIconOptions.CacheCapacity"/>.</summary>
    private const int MaxCacheCapacity = 10000;

    /// <summary>
    /// Returns every problem found in <paramref name="options"/>, one human-readable message per problem.
    /// </summary>
    /// <param name="options">Options to validate.</param>
    /// <returns>An empty list when the options are valid; otherwise the list of problems.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public static IReadOnlyList<string> Validate(FluentIconOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var problems = new List<string>();

        if (!Enum.IsDefined(options.DefaultStyle))
        {
            problems.Add($"DefaultStyle must be a defined FluentIconStyle value (got {(int)options.DefaultStyle}).");
        }

        if (!FluentIconSizes.IsValid(options.DefaultSize))
        {
            problems.Add(
                $"DefaultSize must be one of: {string.Join(", ", FluentIconSizes.All)} (got {options.DefaultSize}).");
        }

        if (options.CacheCapacity < 0 || options.CacheCapacity > MaxCacheCapacity)
        {
            problems.Add(
                $"CacheCapacity must be between 0 and {MaxCacheCapacity} inclusive (got {options.CacheCapacity}).");
        }

        if ((options.DefaultColor >> 24) == 0)
        {
            problems.Add(
                $"DefaultColor must have a non-zero alpha byte (0xAARRGGBB), " +
                $"because a fully transparent default is almost certainly a mistake (got 0x{options.DefaultColor:X8}).");
        }

        return problems;
    }

    /// <summary>
    /// Throws if <paramref name="options"/> contains any problem reported by <see cref="Validate"/>.
    /// </summary>
    /// <param name="options">Options to validate.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// The options are invalid. The message joins all problems with "; ".
    /// </exception>
    public static void ThrowIfInvalid(FluentIconOptions options)
    {
        IReadOnlyList<string> problems = Validate(options);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", problems));
        }
    }
}
