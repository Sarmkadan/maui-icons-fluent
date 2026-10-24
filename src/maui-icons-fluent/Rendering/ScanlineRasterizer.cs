namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// Fills closed polygons into an 8-bit coverage mask using the non-zero winding rule, the fill rule Fluent SVG icons use.
/// Each pixel is sampled on several sub-scanlines, and horizontal span ends are weighted by their overlap with the pixel.
/// </summary>
public static class ScanlineRasterizer
{
    /// <summary>The largest accepted <c>subSamples</c> value.</summary>
    public const int MaxSubSamples = 16;

    /// <summary>
    /// Rasterizes polygons into a coverage mask with the non-zero winding rule.
    /// </summary>
    /// <param name="polygons">Closed polygons in pixel coordinates. Each polygon is implicitly closed and polygons with fewer than three points are ignored.</param>
    /// <param name="width">The mask width, in pixels.</param>
    /// <param name="height">The mask height, in pixels.</param>
    /// <param name="subSamples">The number of sub-scanlines sampled per pixel row.</param>
    /// <returns>A row-major mask of <paramref name="width"/> * <paramref name="height"/> bytes, where 0 is empty and 255 is fully covered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="polygons"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is less than 1, or <paramref name="subSamples"/> is outside 1 to <see cref="MaxSubSamples"/>.</exception>
    public static byte[] FillNonZero(IReadOnlyList<List<(float X, float Y)>> polygons, int width, int height, int subSamples = 4)
    {
        ArgumentNullException.ThrowIfNull(polygons);
        if (width < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be at least 1.");
        }

        if (height < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be at least 1.");
        }

        if (subSamples < 1 || subSamples > MaxSubSamples)
        {
            throw new ArgumentOutOfRangeException(nameof(subSamples), subSamples, $"Sub-sample count must be between 1 and {MaxSubSamples}.");
        }

        var mask = new byte[width * height];
        var coverage = new float[width];
        var crossings = new List<(float X, int Dir)>();
        float sampleWeight = 1f / subSamples;

        for (int row = 0; row < height; row++)
        {
            Array.Clear(coverage);

            for (int s = 0; s < subSamples; s++)
            {
                float sy = row + (s + 0.5f) / subSamples;
                CollectCrossings(polygons, sy, crossings);
                crossings.Sort(static (l, r) => l.X.CompareTo(r.X));

                // Non-zero rule: a span is inside while the accumulated winding number is not zero.
                int winding = 0;
                for (int i = 0; i < crossings.Count - 1; i++)
                {
                    winding += crossings[i].Dir;
                    if (winding != 0)
                    {
                        AddSpan(coverage, crossings[i].X, crossings[i + 1].X, width, sampleWeight);
                    }
                }
            }

            int offset = row * width;
            for (int x = 0; x < width; x++)
            {
                mask[offset + x] = (byte)Math.Clamp(MathF.Round(coverage[x] * 255f), 0f, 255f);
            }
        }

        return mask;
    }

    // Edges use a half-open rule on Y (start <= y < end), so a vertex shared by two edges is counted exactly once.
    private static void CollectCrossings(IReadOnlyList<List<(float X, float Y)>> polygons, float sy, List<(float X, int Dir)> crossings)
    {
        crossings.Clear();
        foreach (var polygon in polygons)
        {
            int count = polygon.Count;
            if (count < 3)
            {
                continue;
            }

            for (int i = 0; i < count; i++)
            {
                var a = polygon[i];
                var b = polygon[i + 1 == count ? 0 : i + 1];

                int dir;
                if (a.Y <= sy && sy < b.Y)
                {
                    dir = 1;
                }
                else if (b.Y <= sy && sy < a.Y)
                {
                    dir = -1;
                }
                else
                {
                    continue;
                }

                float x = a.X + (sy - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                crossings.Add((x, dir));
            }
        }
    }

    // Adds weight * overlap to every pixel the span [left, right) touches; partially covered end pixels get their fraction.
    private static void AddSpan(float[] coverage, float left, float right, int width, float weight)
    {
        float x0 = Math.Clamp(left, 0f, width);
        float x1 = Math.Clamp(right, 0f, width);
        if (x1 <= x0)
        {
            return;
        }

        int first = (int)MathF.Floor(x0);
        int last = Math.Min((int)MathF.Ceiling(x1) - 1, width - 1);
        for (int px = first; px <= last; px++)
        {
            float overlap = MathF.Min(x1, px + 1) - MathF.Max(x0, px);
            if (overlap > 0)
            {
                coverage[px] += overlap * weight;
            }
        }
    }
}
