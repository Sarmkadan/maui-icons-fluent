namespace MauiIcons.Fluent.Internal;

/// <summary>
/// Decodes the compact binary path format produced by <see cref="FluentIconPathWriter"/>.
/// </summary>
public static class FluentIconPathReader
{
    /// <summary>Expected format version in the first byte.</summary>
    private const byte Version = FluentIconPathWriter.Version;

    /// <summary>Coordinate scale: stored values are in 1/64 units.</summary>
    private const float Scale = 64f;

    /// <summary>Largest number of bytes a 32-bit LEB128 varint can occupy.</summary>
    private const int MaxVarintBytes = 5;

    /// <summary>
    /// Decodes a complete path.
    /// </summary>
    /// <param name="data">Encoded path, starting with the header byte.</param>
    /// <returns>The commands in stream order, up to but not including the <c>End</c> opcode.</returns>
    /// <exception cref="InvalidDataException">
    /// The header is not <c>0x01</c>, an opcode is unknown, or the data ends before the <c>End</c> opcode.
    /// </exception>
    public static IReadOnlyList<PathCommand> Read(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            throw new InvalidDataException("Path data is empty; expected a header byte.");
        }

        if (data[0] != Version)
        {
            throw new InvalidDataException(
                $"Unsupported path format header 0x{data[0]:X2}; expected 0x{Version:X2}.");
        }

        var commands = new List<PathCommand>();
        var position = 1;

        while (true)
        {
            if (position >= data.Length)
            {
                throw new InvalidDataException("Path data is truncated: missing End opcode.");
            }

            var opcode = (FluentIconPathOpCode)data[position++];

            switch (opcode)
            {
                case FluentIconPathOpCode.End:
                    return commands;

                case FluentIconPathOpCode.MoveTo:
                    commands.Add(PathCommand.MoveTo(
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position)));
                    break;

                case FluentIconPathOpCode.LineTo:
                    commands.Add(PathCommand.LineTo(
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position)));
                    break;

                case FluentIconPathOpCode.QuadTo:
                    commands.Add(PathCommand.QuadTo(
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position)));
                    break;

                case FluentIconPathOpCode.CubicTo:
                    commands.Add(PathCommand.CubicTo(
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position),
                        ReadCoordinate(data, ref position)));
                    break;

                case FluentIconPathOpCode.Close:
                    commands.Add(PathCommand.Close());
                    break;

                default:
                    throw new InvalidDataException(
                        $"Unknown path opcode 0x{(byte)opcode:X2} at offset {position - 1}.");
            }
        }
    }

    /// <summary>
    /// Decodes a complete path.
    /// </summary>
    /// <param name="data">Encoded path, starting with the header byte.</param>
    /// <returns>The commands in stream order, up to but not including the <c>End</c> opcode.</returns>
    /// <exception cref="InvalidDataException">
    /// The header is not <c>0x01</c>, an opcode is unknown, or the data ends before the <c>End</c> opcode.
    /// </exception>
    public static IReadOnlyList<PathCommand> Read(ReadOnlyMemory<byte> data) => Read(data.Span);

    /// <summary>
    /// Reads one zigzag-encoded unsigned LEB128 varint at <paramref name="position"/> and advances it.
    /// </summary>
    /// <param name="data">Source bytes.</param>
    /// <param name="position">Offset of the first varint byte; advanced past the varint on return.</param>
    /// <returns>The decoded signed value.</returns>
    /// <exception cref="InvalidDataException">The varint runs past the end of <paramref name="data"/> or does not fit in 32 bits.</exception>
    internal static int ReadZigZagVarint(ReadOnlySpan<byte> data, ref int position)
    {
        uint raw = 0;

        for (var i = 0; i < MaxVarintBytes; i++)
        {
            if (position >= data.Length)
            {
                throw new InvalidDataException("Path data is truncated inside a coordinate varint.");
            }

            var b = data[position++];

            // The fifth byte may only carry the top 4 bits of a 32-bit value.
            if (i == MaxVarintBytes - 1 && (b & 0x70) != 0)
            {
                throw new InvalidDataException("Coordinate varint overflows 32 bits.");
            }

            raw |= (uint)(b & 0x7F) << (7 * i);

            if ((b & 0x80) == 0)
            {
                return (int)(raw >> 1) ^ -(int)(raw & 1);
            }
        }

        throw new InvalidDataException("Coordinate varint is longer than 5 bytes.");
    }

    /// <summary>
    /// Reads one coordinate varint and converts it from 1/64 units.
    /// </summary>
    private static float ReadCoordinate(ReadOnlySpan<byte> data, ref int position) =>
        ReadZigZagVarint(data, ref position) / Scale;
}
