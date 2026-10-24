using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using MauiIcons.Fluent.Rendering;

namespace MauiIcons.Fluent.Tests;

public class PngEncoderTests
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] IendChunk = [0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    private const int IhdrOffset = 8;
    private const int ChunkOverhead = 12;

    private sealed record Chunk(string Type, byte[] Data, uint StoredCrc);

    // 3x2 image with six distinct pixels, so any reordering or channel mix-up shows up in the decode check.
    private static readonly byte[] ThreeByTwo =
    [
        1, 2, 3, 4,       5, 6, 7, 8,       9, 10, 11, 12,
        13, 14, 15, 16,   17, 18, 19, 20,   21, 22, 23, 24,
    ];

    private static byte[] Rgba(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(i * 7 + 3);
        }

        return pixels;
    }

    /// <summary>Walks the chunk list that follows the 8-byte signature.</summary>
    private static List<Chunk> ReadChunks(byte[] png)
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

    private static byte[] Inflate(byte[] zlibData)
    {
        using var input = new MemoryStream(zlibData);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    [Fact]
    public void Encode_StartsWithPngSignature()
    {
        byte[] png = PngEncoder.Encode(ThreeByTwo, 3, 2);

        Assert.Equal(PngSignature, png[..8]);
    }

    [Fact]
    public void Encode_WritesIhdrWithDimensionsAndRgbaFormat()
    {
        const int width = 300;
        const int height = 17;
        byte[] png = PngEncoder.Encode(Rgba(width, height), width, height);

        Assert.Equal(13u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(IhdrOffset)));
        Assert.Equal("IHDR", Encoding.ASCII.GetString(png, IhdrOffset + 4, 4));
        Assert.Equal((uint)width, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(IhdrOffset + 8)));
        Assert.Equal((uint)height, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(IhdrOffset + 12)));
        Assert.Equal((byte)8, png[IhdrOffset + 16]);
        Assert.Equal((byte)6, png[IhdrOffset + 17]);
    }

    [Fact]
    public void Encode_EndsWithIendChunk()
    {
        byte[] png = PngEncoder.Encode(ThreeByTwo, 3, 2);

        Assert.Equal(IendChunk, png[^12..]);
    }

    [Fact]
    public void Crc32_OfIendType_MatchesPngConstant()
    {
        uint crc = PngEncoder.Crc32(Encoding.ASCII.GetBytes("IEND"));

        Assert.Equal(0xAE426082u, crc);
    }

    [Fact]
    public void Crc32_OfCheckString_MatchesStandardCheckValue()
    {
        uint crc = PngEncoder.Crc32("123456789"u8);

        Assert.Equal(0xCBF43926u, crc);
    }

    [Fact]
    public void Encode_IdatInflatesToFilteredScanlinesThatReproduceInput()
    {
        const int width = 3;
        const int height = 2;
        int stride = width * 4;
        byte[] png = PngEncoder.Encode(ThreeByTwo, width, height);

        Chunk idat = ReadChunks(png).Single(c => c.Type == "IDAT");
        byte[] raw = Inflate(idat.Data);

        Assert.Equal(height * (1 + stride), raw.Length);

        var reconstructed = new List<byte>();
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * (1 + stride);
            Assert.Equal((byte)0, raw[rowStart]);
            reconstructed.AddRange(raw.AsSpan(rowStart + 1, stride).ToArray());
        }

        Assert.Equal(ThreeByTwo, reconstructed.ToArray());
    }

    [Fact]
    public void Encode_MismatchedBufferLength_Throws()
    {
        // 3x2 RGBA needs 24 bytes; supply 23.
        byte[] tooShort = ThreeByTwo[..23];

        Assert.Throws<ArgumentException>(() => PngEncoder.Encode(tooShort, 3, 2));
    }

    [Fact]
    public void Encode_EveryChunkCrcMatchesTypeAndData()
    {
        byte[] png = PngEncoder.Encode(Rgba(40, 25), 40, 25);

        List<Chunk> chunks = ReadChunks(png);

        Assert.Equal(new[] { "IHDR", "IDAT", "IEND" }, chunks.Select(c => c.Type).ToArray());
        foreach (Chunk chunk in chunks)
        {
            byte[] typeAndData = Encoding.ASCII.GetBytes(chunk.Type).Concat(chunk.Data).ToArray();
            Assert.Equal(PngEncoder.Crc32(typeAndData), chunk.StoredCrc);
        }
    }
}
