using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// Converts decoded path commands into closed, scaled polygons that a renderer can fill.
/// Curves are subdivided uniformly; the segment count grows with the length of each curve's control polygon.
/// </summary>
public static class PathFlattener
{
    private const float PointEpsilon = 1e-4f;
    private const int MaxSegments = 64;

    /// <summary>
    /// Flattens a sequence of path commands into closed polygons, one per sub-path.
    /// </summary>
    /// <param name="commands">The decoded path commands, in drawing order.</param>
    /// <param name="scale">Factor applied to every coordinate of the output.</param>
    /// <param name="tolerance">Maximum allowed deviation of a flattened curve, in output units before scaling is applied.</param>
    /// <returns>
    /// One point list per sub-path. Every sub-path is implicitly closed, consecutive duplicate points are removed,
    /// and sub-paths with fewer than three points are dropped.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="commands"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scale"/> or <paramref name="tolerance"/> is not a positive finite number.</exception>
    public static List<List<(float X, float Y)>> Flatten(IReadOnlyList<PathCommand> commands, float scale, float tolerance = 0.25f)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (!float.IsFinite(scale) || scale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "Scale must be a positive finite number.");
        }

        if (!float.IsFinite(tolerance) || tolerance <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tolerance), tolerance, "Tolerance must be a positive finite number.");
        }

        var polygons = new List<List<(float X, float Y)>>();
        var current = new List<(float X, float Y)>();

        // Cursor and sub-path start are kept in unscaled units so control-polygon lengths match the formula.
        (float X, float Y) cursor = (0, 0);
        (float X, float Y) start = (0, 0);

        foreach (var cmd in commands)
        {
            switch (cmd.Op)
            {
                case FluentIconPathOpCode.MoveTo:
                    EndSubpath(polygons, current);
                    cursor = start = (cmd.X0, cmd.Y0);
                    AddPoint(current, Scale(cursor, scale));
                    break;

                case FluentIconPathOpCode.LineTo:
                    BeginIfEmpty(current, cursor, scale);
                    cursor = (cmd.X0, cmd.Y0);
                    AddPoint(current, Scale(cursor, scale));
                    break;

                case FluentIconPathOpCode.QuadTo:
                    {
                        BeginIfEmpty(current, cursor, scale);
                        var p0 = cursor;
                        var p1 = (cmd.X0, cmd.Y0);
                        var p2 = (cmd.X1, cmd.Y1);
                        int segments = SegmentCount(ControlPolygonLength([p0, p1, p2]), scale, tolerance);
                        for (int i = 1; i <= segments; i++)
                        {
                            float t = i / (float)segments;
                            AddPoint(current, Scale(EvaluateQuad(p0, p1, p2, t), scale));
                        }

                        cursor = p2;
                        break;
                    }

                case FluentIconPathOpCode.CubicTo:
                    {
                        BeginIfEmpty(current, cursor, scale);
                        var p0 = cursor;
                        var p1 = (cmd.X0, cmd.Y0);
                        var p2 = (cmd.X1, cmd.Y1);
                        var p3 = (cmd.X2, cmd.Y2);
                        int segments = SegmentCount(ControlPolygonLength([p0, p1, p2, p3]), scale, tolerance);
                        for (int i = 1; i <= segments; i++)
                        {
                            float t = i / (float)segments;
                            AddPoint(current, Scale(EvaluateCubic(p0, p1, p2, p3, t), scale));
                        }

                        cursor = p3;
                        break;
                    }

                case FluentIconPathOpCode.Close:
                    EndSubpath(polygons, current);
                    cursor = start;
                    break;
            }
        }

        EndSubpath(polygons, current);
        return polygons;
    }

    /// <summary>
    /// Sums the lengths of the segments connecting consecutive control points.
    /// </summary>
    /// <param name="points">The control points, in order. Fewer than two points yields zero.</param>
    /// <returns>The total length of the control polygon.</returns>
    internal static float ControlPolygonLength(ReadOnlySpan<(float X, float Y)> points)
    {
        float length = 0;
        for (int i = 1; i < points.Length; i++)
        {
            float dx = points[i].X - points[i - 1].X;
            float dy = points[i].Y - points[i - 1].Y;
            length += MathF.Sqrt(dx * dx + dy * dy);
        }

        return length;
    }

    private static int SegmentCount(float controlPolygonLength, float scale, float tolerance)
    {
        float raw = MathF.Ceiling(MathF.Sqrt(controlPolygonLength * scale / tolerance));
        return (int)Math.Clamp(raw, 1f, MaxSegments);
    }

    private static (float X, float Y) EvaluateQuad((float X, float Y) p0, (float X, float Y) p1, (float X, float Y) p2, float t)
    {
        float mt = 1 - t;
        float a = mt * mt;
        float b = 2 * mt * t;
        float c = t * t;
        return (a * p0.X + b * p1.X + c * p2.X, a * p0.Y + b * p1.Y + c * p2.Y);
    }

    private static (float X, float Y) EvaluateCubic(
        (float X, float Y) p0,
        (float X, float Y) p1,
        (float X, float Y) p2,
        (float X, float Y) p3,
        float t)
    {
        float mt = 1 - t;
        float a = mt * mt * mt;
        float b = 3 * mt * mt * t;
        float c = 3 * mt * t * t;
        float d = t * t * t;
        return (
            a * p0.X + b * p1.X + c * p2.X + d * p3.X,
            a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
    }

    private static (float X, float Y) Scale((float X, float Y) p, float scale) =>
        (p.X * scale, p.Y * scale);

    // A segment that continues from a closed or empty sub-path starts at the current cursor point.
    private static void BeginIfEmpty(List<(float X, float Y)> current, (float X, float Y) cursor, float scale)
    {
        if (current.Count == 0)
        {
            AddPoint(current, Scale(cursor, scale));
        }
    }

    private static void AddPoint(List<(float X, float Y)> current, (float X, float Y) point)
    {
        if (current.Count > 0 && NearlyEqual(current[^1], point))
        {
            return;
        }

        current.Add(point);
    }

    // Finishes the open sub-path (fills are always closed) and resets the buffer for the next one.
    private static void EndSubpath(List<List<(float X, float Y)>> polygons, List<(float X, float Y)> current)
    {
        if (current.Count > 1 && NearlyEqual(current[^1], current[0]))
        {
            current.RemoveAt(current.Count - 1);
        }

        if (current.Count >= 3)
        {
            polygons.Add(new List<(float X, float Y)>(current));
        }

        current.Clear();
    }

    private static bool NearlyEqual((float X, float Y) a, (float X, float Y) b) =>
        MathF.Abs(a.X - b.X) < PointEpsilon && MathF.Abs(a.Y - b.Y) < PointEpsilon;
}
