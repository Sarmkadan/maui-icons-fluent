using MauiIcons.Fluent.Internal;
using MauiIcons.Fluent.Rendering;

namespace MauiIcons.Fluent.Tests;

public class RasterizationTests
{
    private const int Width = 10;
    private const int Height = 10;

    private static List<(float X, float Y)> Rect(float x0, float y0, float x1, float y1) =>
        [(x0, y0), (x1, y0), (x1, y1), (x0, y1)];

    private static byte At(byte[] mask, int x, int y) => mask[y * Width + x];

    // ---- PathFlattener ----

    [Fact]
    public void Flatten_Square_YieldsOnePolygonWithFourScaledPoints()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(1, 1),
            PathCommand.LineTo(2, 1),
            PathCommand.LineTo(2, 2),
            PathCommand.LineTo(1, 2),
            PathCommand.Close(),
        };

        var polygons = PathFlattener.Flatten(commands, scale: 10);

        var polygon = Assert.Single(polygons);
        Assert.Equal(
            [(10f, 10f), (20f, 10f), (20f, 20f), (10f, 20f)],
            polygon);
    }

    [Fact]
    public void Flatten_CubicTo_ProducesCurveSamplesEndingAtEndpoint()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(0, 0),
            PathCommand.CubicTo(0, 10, 10, 10, 10, 0),
            PathCommand.Close(),
        };

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale: 1));

        Assert.True(polygon.Count > 2, $"Expected more than 2 points, got {polygon.Count}.");
        var last = polygon[^1];
        Assert.InRange(last.X, 10f - 1e-3f, 10f + 1e-3f);
        Assert.InRange(last.Y, 0f - 1e-3f, 0f + 1e-3f);
    }

    [Fact]
    public void Flatten_SubpathWithTwoPoints_IsDropped()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(0, 0),
            PathCommand.LineTo(5, 0),
            PathCommand.Close(),
            PathCommand.MoveTo(1, 1),
            PathCommand.LineTo(2, 1),
            PathCommand.LineTo(2, 2),
            PathCommand.Close(),
        };

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale: 1));

        Assert.Equal([(1f, 1f), (2f, 1f), (2f, 2f)], polygon);
    }

    [Fact]
    public void Flatten_MoveToWithoutClose_StillYieldsImplicitlyClosedPolygon()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(0, 0),
            PathCommand.LineTo(4, 0),
            PathCommand.LineTo(0, 4),
        };

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale: 1));

        Assert.Equal([(0f, 0f), (4f, 0f), (0f, 4f)], polygon);
    }

    [Fact]
    public void Flatten_LargeCircle_DeviatesLessThanTolerance()
    {
        const float scale = 170;
        var commands = SvgPathParser.Parse("M12 2A10 10 0 1 1 12 22A10 10 0 1 1 12 2Z");

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale, tolerance: 0.25f));

        const float cx = 12 * scale;
        const float cy = 12 * scale;
        const float radius = 10 * scale;

        float Distance((float X, float Y) p) => MathF.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));

        Assert.All(polygon, p => Assert.InRange(Distance(p), radius - 0.5f, radius + 0.5f));

        for (int i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var mid = ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
            Assert.InRange(Distance(mid), radius - 0.5f, radius + 0.5f);
        }
    }

    [Fact]
    public void Flatten_StraightCubic_UsesOneSegment()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(0, 0),
            PathCommand.CubicTo(1, 0, 2, 0, 3, 0),
            PathCommand.LineTo(0, 1),
            PathCommand.Close(),
        };

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale: 1));

        Assert.Equal([(0f, 0f), (3f, 0f), (0f, 1f)], polygon);
    }

    [Fact]
    public void Flatten_SmallScale_StillAtLeastOneSegment()
    {
        var commands = new[]
        {
            PathCommand.MoveTo(0, 0),
            PathCommand.CubicTo(0, 10, 10, 10, 10, 0),
            PathCommand.LineTo(0, 5),
            PathCommand.Close(),
        };

        var polygon = Assert.Single(PathFlattener.Flatten(commands, scale: 0.001f));

        Assert.Equal(3, polygon.Count);
        Assert.InRange(polygon[1].X, 0.01f - 1e-4f, 0.01f + 1e-4f);
        Assert.InRange(polygon[1].Y, -1e-4f, 1e-4f);
    }

    // ---- ScanlineRasterizer ----

    [Fact]
    public void FillNonZero_AxisAlignedSquare_FullCoverageInsideZeroOutside()
    {
        var mask = ScanlineRasterizer.FillNonZero([Rect(2, 2, 6, 6)], Width, Height);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                bool inside = x >= 2 && x < 6 && y >= 2 && y < 6;
                Assert.Equal(inside ? (byte)255 : (byte)0, At(mask, x, y));
            }
        }

        long total = mask.Sum(b => (long)b);
        Assert.InRange(total, 16 * 255 * 0.99, 16 * 255 * 1.01);
    }

    [Fact]
    public void FillNonZero_HalfPixelOffsetSquare_PartiallyCoversBoundaryPixels()
    {
        var mask = ScanlineRasterizer.FillNonZero([Rect(2.5f, 2.5f, 6.5f, 6.5f)], Width, Height);

        // Interior pixels are fully covered; the boundary column/row pixels carry a fractional value.
        Assert.Equal(255, At(mask, 4, 4));

        byte leftEdge = At(mask, 2, 4);
        byte topEdge = At(mask, 4, 2);
        byte rightEdge = At(mask, 6, 4);
        byte bottomEdge = At(mask, 4, 6);

        Assert.True(leftEdge > 0 && leftEdge < 255, $"Left edge coverage was {leftEdge}.");
        Assert.True(topEdge > 0 && topEdge < 255, $"Top edge coverage was {topEdge}.");
        Assert.True(rightEdge > 0 && rightEdge < 255, $"Right edge coverage was {rightEdge}.");
        Assert.True(bottomEdge > 0 && bottomEdge < 255, $"Bottom edge coverage was {bottomEdge}.");
    }

    [Fact]
    public void FillNonZero_RingWithOppositeInnerWinding_LeavesCenterEmpty()
    {
        var outer = Rect(0, 0, 10, 10);
        // Reversed winding relative to the outer square.
        var inner = new List<(float X, float Y)> { (3, 3), (3, 7), (7, 7), (7, 3) };

        var mask = ScanlineRasterizer.FillNonZero([outer, inner], Width, Height);

        Assert.Equal(0, At(mask, 5, 5));
        Assert.Equal(255, At(mask, 1, 1));
    }

    [Fact]
    public void FillNonZero_RingWithSameInnerWinding_FillsCenter()
    {
        var outer = Rect(0, 0, 10, 10);
        // Same winding as the outer square; non-zero accumulates to -2 inside the hole.
        var inner = Rect(3, 3, 7, 7);

        var mask = ScanlineRasterizer.FillNonZero([outer, inner], Width, Height);

        Assert.Equal(255, At(mask, 5, 5));
    }

    [Fact]
    public void FillNonZero_PolygonsEntirelyOutsideCanvas_ReturnsZeroMask()
    {
        var polygons = new List<List<(float X, float Y)>>
        {
            Rect(20, 20, 30, 30),   // right and below
            Rect(-10, 2, -5, 6),    // left
            Rect(2, -10, 6, -5),    // above
            Rect(12, 2, 16, 6),     // right
        };

        var mask = ScanlineRasterizer.FillNonZero(polygons, Width, Height);

        Assert.Equal(Width * Height, mask.Length);
        Assert.All(mask, b => Assert.Equal(0, b));
    }

    [Fact]
    public void FillNonZero_EmptyPolygonList_ReturnsZeroFilledMask()
    {
        var mask = ScanlineRasterizer.FillNonZero(new List<List<(float X, float Y)>>(), Width, Height);

        Assert.Equal(Width * Height, mask.Length);
        Assert.All(mask, b => Assert.Equal(0, b));
    }
}
