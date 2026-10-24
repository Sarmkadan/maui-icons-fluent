namespace MauiIcons.Fluent.Internal;

/// <summary>
/// One decoded record of the compact path format.
/// Coordinates are stored in the order they appear in the binary record:
/// <c>MoveTo</c>/<c>LineTo</c> use <c>(X0, Y0)</c>;
/// <c>QuadTo</c> uses <c>(X0, Y0)</c> for the control point and <c>(X1, Y1)</c> for the end point;
/// <c>CubicTo</c> uses <c>(X0, Y0)</c> and <c>(X1, Y1)</c> for the control points and <c>(X2, Y2)</c> for the end point.
/// Coordinates that a given opcode does not use are <c>0</c>.
/// </summary>
/// <param name="Op">The opcode of this record.</param>
/// <param name="X0">First X coordinate.</param>
/// <param name="Y0">First Y coordinate.</param>
/// <param name="X1">Second X coordinate.</param>
/// <param name="Y1">Second Y coordinate.</param>
/// <param name="X2">Third X coordinate.</param>
/// <param name="Y2">Third Y coordinate.</param>
public readonly record struct PathCommand(
    FluentIconPathOpCode Op,
    float X0,
    float Y0,
    float X1,
    float Y1,
    float X2,
    float Y2)
{
    /// <summary>Creates a <c>MoveTo</c> command that starts a new sub-path.</summary>
    /// <param name="x">X coordinate of the target point.</param>
    /// <param name="y">Y coordinate of the target point.</param>
    /// <returns>The command.</returns>
    public static PathCommand MoveTo(float x, float y) =>
        new(FluentIconPathOpCode.MoveTo, x, y, 0, 0, 0, 0);

    /// <summary>Creates a <c>LineTo</c> command.</summary>
    /// <param name="x">X coordinate of the target point.</param>
    /// <param name="y">Y coordinate of the target point.</param>
    /// <returns>The command.</returns>
    public static PathCommand LineTo(float x, float y) =>
        new(FluentIconPathOpCode.LineTo, x, y, 0, 0, 0, 0);

    /// <summary>Creates a <c>QuadTo</c> command (quadratic Bézier curve).</summary>
    /// <param name="cx">X coordinate of the control point.</param>
    /// <param name="cy">Y coordinate of the control point.</param>
    /// <param name="x">X coordinate of the end point.</param>
    /// <param name="y">Y coordinate of the end point.</param>
    /// <returns>The command.</returns>
    public static PathCommand QuadTo(float cx, float cy, float x, float y) =>
        new(FluentIconPathOpCode.QuadTo, cx, cy, x, y, 0, 0);

    /// <summary>Creates a <c>CubicTo</c> command (cubic Bézier curve).</summary>
    /// <param name="c1x">X coordinate of the first control point.</param>
    /// <param name="c1y">Y coordinate of the first control point.</param>
    /// <param name="c2x">X coordinate of the second control point.</param>
    /// <param name="c2y">Y coordinate of the second control point.</param>
    /// <param name="x">X coordinate of the end point.</param>
    /// <param name="y">Y coordinate of the end point.</param>
    /// <returns>The command.</returns>
    public static PathCommand CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) =>
        new(FluentIconPathOpCode.CubicTo, c1x, c1y, c2x, c2y, x, y);

    /// <summary>Creates a <c>Close</c> command that closes the current sub-path.</summary>
    /// <returns>The command.</returns>
    public static PathCommand Close() =>
        new(FluentIconPathOpCode.Close, 0, 0, 0, 0, 0, 0);
}
