namespace MauiIcons.Fluent.Internal;

/// <summary>
/// Builds the compact binary path format stored in <c>FluentIcon.PathData</c>.
/// <para>
/// Layout:
/// </para>
/// <list type="bullet">
/// <item><description>Header: one byte <c>0x01</c> (format version).</description></item>
/// <item><description>Records: one <see cref="FluentIconPathOpCode"/> byte followed by the
/// coordinates of that opcode, in this order:
/// <c>MoveTo</c>/<c>LineTo</c> <c>(x, y)</c>;
/// <c>QuadTo</c> <c>(cx, cy, x, y)</c>;
/// <c>CubicTo</c> <c>(c1x, c1y, c2x, c2y, x, y)</c>;
/// <c>Close</c> has none.</description></item>
/// <item><description>Terminator: a single <c>End</c> byte (<c>0x00</c>), appended by
/// <see cref="ToArray"/>.</description></item>
/// </list>
/// <para>
/// Each coordinate is a float rounded to 1/64 units, i.e. <c>(int)MathF.Round(value * 64)</c>,
/// zigzag-encoded and written as an unsigned LEB128 varint (7 bits per byte, least significant
/// group first, high bit set on every byte except the last).
/// </para>
/// </summary>
public sealed class FluentIconPathWriter
{
    /// <summary>Format version written as the first byte of every path.</summary>
    public const byte Version = 0x01;

    /// <summary>Coordinate scale: values are stored in 1/64 units.</summary>
    private const float Scale = 64f;

    private readonly List<byte> _buffer = [Version];

    /// <summary>
    /// Appends a <c>MoveTo</c> record that starts a new sub-path.
    /// </summary>
    /// <param name="x">X coordinate of the target point.</param>
    /// <param name="y">Y coordinate of the target point.</param>
    /// <returns>This writer, for chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite or is out of range; the writer is left unchanged.</exception>
    public FluentIconPathWriter MoveTo(float x, float y)
    {
        EnsureEncodable(x, nameof(x));
        EnsureEncodable(y, nameof(y));

        _buffer.Add((byte)FluentIconPathOpCode.MoveTo);
        WriteCoordinate(x);
        WriteCoordinate(y);
        return this;
    }

    /// <summary>
    /// Appends a <c>LineTo</c> record.
    /// </summary>
    /// <param name="x">X coordinate of the target point.</param>
    /// <param name="y">Y coordinate of the target point.</param>
    /// <returns>This writer, for chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite or is out of range; the writer is left unchanged.</exception>
    public FluentIconPathWriter LineTo(float x, float y)
    {
        EnsureEncodable(x, nameof(x));
        EnsureEncodable(y, nameof(y));

        _buffer.Add((byte)FluentIconPathOpCode.LineTo);
        WriteCoordinate(x);
        WriteCoordinate(y);
        return this;
    }

    /// <summary>
    /// Appends a <c>QuadTo</c> record (quadratic Bézier curve).
    /// </summary>
    /// <param name="cx">X coordinate of the control point.</param>
    /// <param name="cy">Y coordinate of the control point.</param>
    /// <param name="x">X coordinate of the end point.</param>
    /// <param name="y">Y coordinate of the end point.</param>
    /// <returns>This writer, for chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite or is out of range; the writer is left unchanged.</exception>
    public FluentIconPathWriter QuadTo(float cx, float cy, float x, float y)
    {
        EnsureEncodable(cx, nameof(cx));
        EnsureEncodable(cy, nameof(cy));
        EnsureEncodable(x, nameof(x));
        EnsureEncodable(y, nameof(y));

        _buffer.Add((byte)FluentIconPathOpCode.QuadTo);
        WriteCoordinate(cx);
        WriteCoordinate(cy);
        WriteCoordinate(x);
        WriteCoordinate(y);
        return this;
    }

    /// <summary>
    /// Appends a <c>CubicTo</c> record (cubic Bézier curve).
    /// </summary>
    /// <param name="c1x">X coordinate of the first control point.</param>
    /// <param name="c1y">Y coordinate of the first control point.</param>
    /// <param name="c2x">X coordinate of the second control point.</param>
    /// <param name="c2y">Y coordinate of the second control point.</param>
    /// <param name="x">X coordinate of the end point.</param>
    /// <param name="y">Y coordinate of the end point.</param>
    /// <returns>This writer, for chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite or is out of range; the writer is left unchanged.</exception>
    public FluentIconPathWriter CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
    {
        EnsureEncodable(c1x, nameof(c1x));
        EnsureEncodable(c1y, nameof(c1y));
        EnsureEncodable(c2x, nameof(c2x));
        EnsureEncodable(c2y, nameof(c2y));
        EnsureEncodable(x, nameof(x));
        EnsureEncodable(y, nameof(y));

        _buffer.Add((byte)FluentIconPathOpCode.CubicTo);
        WriteCoordinate(c1x);
        WriteCoordinate(c1y);
        WriteCoordinate(c2x);
        WriteCoordinate(c2y);
        WriteCoordinate(x);
        WriteCoordinate(y);
        return this;
    }

    /// <summary>
    /// Appends a <c>Close</c> record that closes the current sub-path.
    /// </summary>
    /// <returns>This writer, for chaining.</returns>
    public FluentIconPathWriter Close()
    {
        _buffer.Add((byte)FluentIconPathOpCode.Close);
        return this;
    }

    /// <summary>
    /// Returns the encoded path: the header and records written so far, followed by the
    /// <c>End</c> opcode. The internal buffer is not modified, so calling this method
    /// repeatedly returns the same bytes.
    /// </summary>
    /// <returns>A new array containing the complete encoded path.</returns>
    public byte[] ToArray()
    {
        var result = new byte[_buffer.Count + 1];
        _buffer.CopyTo(result, 0);
        result[^1] = (byte)FluentIconPathOpCode.End;
        return result;
    }

    /// <summary>
    /// Quantizes a coordinate to 1/64 units, zigzag-encodes it and appends it as a varint.
    /// </summary>
    private void WriteCoordinate(float value) =>
        WriteZigZagVarint(_buffer, (int)MathF.Round(value * Scale));

    /// <summary>
    /// Throws if <paramref name="value"/> is not finite or would not fit in an <c>int</c> after scaling.
    /// </summary>
    private static void EnsureEncodable(float value, string paramName)
    {
        var scaled = MathF.Round(value * Scale);

        // 2^31 is the first float outside the int range, so the bounds are exclusive on that side.
        if (!float.IsFinite(value) || scaled >= 2147483648f || scaled < -2147483648f)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                "Coordinate must be finite and within +/-33554431 design units.");
        }
    }

    /// <summary>
    /// Zigzag-encodes <paramref name="value"/> (so small magnitudes of either sign stay short)
    /// and appends it to <paramref name="buffer"/> as an unsigned LEB128 varint.
    /// </summary>
    /// <param name="buffer">Destination buffer.</param>
    /// <param name="value">Signed value to encode.</param>
    internal static void WriteZigZagVarint(List<byte> buffer, int value)
    {
        var zigzag = (uint)((value << 1) ^ (value >> 31));

        while (zigzag >= 0x80)
        {
            buffer.Add((byte)(zigzag | 0x80));
            zigzag >>= 7;
        }

        buffer.Add((byte)zigzag);
    }
}
