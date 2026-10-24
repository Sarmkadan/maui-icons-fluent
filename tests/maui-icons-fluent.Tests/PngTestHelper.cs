using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace MauiIcons.Fluent.Tests;

/// <summary>
/// Reads PNG files back for assertions. It parses the container and inflates IDAT on its own, so tests do not
/// depend on the encoder's code paths.
/// </summary>
internal static class PngTestHelper
{
    internal static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private const int ChunkOverhead = 12;

    internal sealed record Chunk(string Type, byte[] Data, uint StoredCrc);

    /// <summary>An 8-bit RGBA image decoded from a PNG, with rows stored top to bottom.</summary>
    internal sealed record DecodedPng(int Width, int Height, byte[] Rgba);

    /// <summary>Walks the chunk list that follows the 8-byte signature.</summary>
    internal static List<Chunk> ReadChunks(byte[] png)
    {
        var chunks = new List<Chunk>();
        int offset = PngSignature.Length;
        while (offset < png.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset));
            string type = Encoding.ASCII.GetString(png, offset + 4, 4);
            byte[] data = png.AsSpan(offset + 8, length).ToArray();
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + 8 + length));
            chunks.Add(new Chunk(type, data, crc));
            offset += ChunkOverhead + length;
        }

        Assert.Equal(png.Length, offset);
        return chunks;
    }

    /// <summary>Decompresses a zlib stream, such as the payload of an IDAT chunk.</summary>
    internal static byte[] Inflate(byte[] zlibData)
    {
        using var input = new MemoryStream(zlibData);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    /// <summary>
    /// Decodes a PNG written as 8-bit RGBA with one IDAT chunk and filter type 0 on every row, which is what
    /// <see cref="Rendering.PngEncoder"/> produces.
    /// </summary>
    internal static DecodedPng DecodeRgba(byte[] png)
    {
        List<Chunk> chunks = ReadChunks(png);

        Chunk ihdr = chunks.Single(c => c.Type == "IHDR");
        int width = (int)BinaryPrimitives.ReadUInt32BigEndian(ihdr.Data.AsSpan(0));
        int height = (int)BinaryPrimitives.ReadUInt32BigEndian(ihdr.Data.AsSpan(4));
        Assert.Equal((byte)8, ihdr.Data[8]);
        Assert.Equal((byte)6, ihdr.Data[9]);

        byte[] raw = Inflate(chunks.Single(c => c.Type == "IDAT").Data);
        int stride = width * 4;
        Assert.Equal(height * (1 + stride), raw.Length);

        var rgba = new byte[height * stride];
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * (1 + stride);
            Assert.Equal((byte)0, raw[rowStart]);
            raw.AsSpan(rowStart + 1, stride).CopyTo(rgba.AsSpan(y * stride));
        }

        return new DecodedPng(width, height, rgba);
    }
}
