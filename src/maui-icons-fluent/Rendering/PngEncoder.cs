using System.Buffers.Binary;
using System.IO.Compression;

namespace MauiIcons.Fluent.Rendering;

/// <summary>
/// Encodes raw 8-bit RGBA pixel data as a PNG image using only the base class library.
/// </summary>
public static class PngEncoder
{
    private const int BytesPerPixel = 4;
    private const int ChunkHeaderLength = 8;
    private const int ChunkTrailerLength = 4;

    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly Lazy<uint[]> CrcTable = new(BuildCrcTable);

    /// <summary>
    /// Writes a PNG image to a stream.
    /// </summary>
    /// <param name="output">The stream that receives the encoded PNG. It is not closed.</param>
    /// <param name="rgba">Row-major pixels, four bytes per pixel (R, G, B, A), with no padding between rows.</param>
    /// <param name="width">The image width, in pixels.</param>
    /// <param name="height">The image height, in pixels.</param>
    /// <exception cref="ArgumentNullException"><paramref name="output"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is not positive.</exception>
    /// <exception cref="ArgumentException"><paramref name="rgba"/> does not hold exactly <paramref name="width"/> * <paramref name="height"/> * 4 bytes.</exception>
    public static void Encode(Stream output, ReadOnlySpan<byte> rgba, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(output);
        ValidateImage(rgba, width, height);

        output.Write(Signature);
        WriteChunk(output, "IHDR"u8, BuildHeader(width, height));
        WriteChunk(output, "IDAT"u8, Compress(rgba, width, height));
        WriteChunk(output, "IEND"u8, ReadOnlySpan<byte>.Empty);
    }

    /// <summary>
    /// Encodes raw 8-bit RGBA pixel data as a PNG image.
    /// </summary>
    /// <param name="rgba">Row-major pixels, four bytes per pixel (R, G, B, A), with no padding between rows.</param>
    /// <param name="width">The image width, in pixels.</param>
    /// <param name="height">The image height, in pixels.</param>
    /// <returns>The encoded PNG file.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is not positive.</exception>
    /// <exception cref="ArgumentException"><paramref name="rgba"/> does not hold exactly <paramref name="width"/> * <paramref name="height"/> * 4 bytes.</exception>
    public static byte[] Encode(ReadOnlySpan<byte> rgba, int width, int height)
    {
        using var stream = new MemoryStream();
        Encode(stream, rgba, width, height);
        return stream.ToArray();
    }

    /// <summary>
    /// Computes the CRC-32 (polynomial 0xEDB88320) used by PNG chunks.
    /// </summary>
    /// <param name="data">The bytes to checksum.</param>
    /// <returns>The CRC-32 of <paramref name="data"/>.</returns>
    internal static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint[] table = CrcTable.Value;
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in data)
        {
            crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static void ValidateImage(ReadOnlySpan<byte> rgba, int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be positive.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be positive.");
        }

        long expected = (long)width * height * BytesPerPixel;
        if (rgba.Length != expected)
        {
            throw new ArgumentException($"Expected {expected} RGBA bytes for a {width}x{height} image, but got {rgba.Length}.", nameof(rgba));
        }
    }

    private static byte[] BuildHeader(int width, int height)
    {
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), (uint)height);
        header[8] = 8; // bit depth
        header[9] = 6; // color type: RGBA
        header[10] = 0; // compression method: deflate
        header[11] = 0; // filter method: adaptive
        header[12] = 0; // interlace method: none
        return header;
    }

    private static byte[] Compress(ReadOnlySpan<byte> rgba, int width, int height)
    {
        int stride = width * BytesPerPixel;
        using var buffer = new MemoryStream();
        using (var zlib = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (int y = 0; y < height; y++)
            {
                zlib.WriteByte(0); // filter type: None
                zlib.Write(rgba.Slice(y * stride, stride));
            }
        }

        return buffer.ToArray();
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        // Layout: length | type | data | CRC over type and data.
        var chunk = new byte[ChunkHeaderLength + data.Length + ChunkTrailerLength];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        type.CopyTo(chunk.AsSpan(4));
        data.CopyTo(chunk.AsSpan(ChunkHeaderLength));

        uint crc = Crc32(chunk.AsSpan(4, 4 + data.Length));
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(ChunkHeaderLength + data.Length), crc);
        output.Write(chunk);
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < table.Length; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
