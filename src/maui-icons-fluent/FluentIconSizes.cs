using System.Collections.Immutable;

namespace MauiIcons.Fluent;

/// <summary>
/// The design sizes that Fluent UI System icons are drawn at.
/// </summary>
public static class FluentIconSizes
{
    /// <summary>All valid design sizes in device-independent units, in ascending order.</summary>
    public static readonly ImmutableArray<int> All = ImmutableArray.Create(16, 20, 24, 28, 32, 48);

    /// <summary>
    /// Returns whether <paramref name="size"/> is one of the values in <see cref="All"/>.
    /// </summary>
    /// <param name="size">Design size to check.</param>
    /// <returns><c>true</c> if the size is valid; otherwise <c>false</c>.</returns>
    public static bool IsValid(int size) => All.Contains(size);
}
