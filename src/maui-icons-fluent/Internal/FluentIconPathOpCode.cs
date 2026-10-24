namespace MauiIcons.Fluent.Internal;

/// <summary>
/// Opcodes of the compact path format consumed through <c>FluentIcon.PathData</c>.
/// Each record starts with one opcode byte, followed by its coordinates.
/// See <see cref="FluentIconPathWriter"/> for the full format description.
/// </summary>
public enum FluentIconPathOpCode : byte
{
    /// <summary>Terminates the record sequence. No coordinates.</summary>
    End = 0,

    /// <summary>Starts a new sub-path. Coordinates: <c>x, y</c>.</summary>
    MoveTo = 1,

    /// <summary>Straight line to a point. Coordinates: <c>x, y</c>.</summary>
    LineTo = 2,

    /// <summary>Quadratic Bézier curve. Coordinates: <c>cx, cy, x, y</c>.</summary>
    QuadTo = 3,

    /// <summary>Cubic Bézier curve. Coordinates: <c>c1x, c1y, c2x, c2y, x, y</c>.</summary>
    CubicTo = 4,

    /// <summary>Closes the current sub-path. No coordinates.</summary>
    Close = 5,
}
