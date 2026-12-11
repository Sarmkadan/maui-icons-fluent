using System.Buffers.Binary;
using MauiIcons.Fluent.Internal;
using MauiIcons.Fluent.Rendering;
using static MauiIcons.Fluent.Tests.PngTestHelper;

namespace MauiIcons.Fluent.Tests;

public class SoftwareFluentIconRendererTests
{
    private const uint Black = 0xFF000000;
    private const uint HalfTransparentRed = 0x80FF0000;

    private static readonly SoftwareFluentIconRenderer Renderer = new();

    /// <summary>A 24-unit icon whose only sub-path is a filled square from (4,4) to (20,20).</summary>
    private static FluentIcon SquareIcon()
    {
        byte[] path = new FluentIconPathWriter()
            .MoveTo(4, 4)
            .LineTo(20, 4)
            .LineTo(20, 20)
            .LineTo(4, 20)
            .Close()
            .ToArray();

        return new FluentIcon("Square", FluentIconStyle.Filled, 24, path);
    }

    private static async Task<byte[]> RenderBytesAsync(FluentIcon icon, FluentIconRenderRequest request)
    {
        using Stream stream = await Renderer.RenderAsync(icon, request);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static (byte R, byte G, byte B, byte A) PixelAt(DecodedPng image, int x, int y)
    {
        int offset = (y * image.Width + x) * 4;
        return (image.Rgba[offset], image.Rgba[offset + 1], image.Rgba[offset + 2], image.Rgba[offset + 3]);
    }

    [Fact]
    public async Task RenderAsync_ReturnsStreamAtStartContainingPngWithIhdrOf24x24()
    {
        using Stream stream = await Renderer.RenderAsync(SquareIcon(), new FluentIconRenderRequest(24, Black, 1.0));

        Assert.Equal(0, stream.Position);

        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        byte[] png = copy.ToArray();

        Assert.Equal(PngSignature, png[..8]);

        var ihdr = ReadChunks(png).First();
        Assert.Equal("IHDR", ihdr.Type);
        Assert.Equal(24u, BinaryPrimitives.ReadUInt32BigEndian(ihdr.Data.AsSpan(0)));
        Assert.Equal(24u, BinaryPrimitives.ReadUInt32BigEndian(ihdr.Data.AsSpan(4)));
    }

    [Fact]
    public async Task RenderAsync_PixelSizeIsSizeTimesScale()
    {
        DecodedPng scaled = DecodeRgba(await RenderBytesAsync(SquareIcon(), new FluentIconRenderRequest(24, Black, 2.0)));
        DecodedPng sized = DecodeRgba(await RenderBytesAsync(SquareIcon(), new FluentIconRenderRequest(30, Black, 1.0)));

        Assert.Equal((48, 48), (scaled.Width, scaled.Height));
        Assert.Equal((30, 30), (sized.Width, sized.Height));
    }

    [Fact]
    public async Task RenderAsync_FilledSquare_CenterIsOpaqueBlackAndCornerIsTransparent()
    {
        DecodedPng image = DecodeRgba(await RenderBytesAsync(SquareIcon(), new FluentIconRenderRequest(24, Black, 1.0)));

        Assert.Equal((0, 0, 0, 255), PixelAt(image, 12, 12));
        Assert.Equal(0, PixelAt(image, 0, 0).A);
    }

    [Fact]
    public async Task RenderAsync_SemiTransparentColor_UsesStraightAlpha()
    {
        DecodedPng image = DecodeRgba(await RenderBytesAsync(SquareIcon(), new FluentIconRenderRequest(24, HalfTransparentRed, 1.0)));

        var center = PixelAt(image, 12, 12);
        Assert.Equal(255, center.R);
        Assert.Equal(0, center.G);
        Assert.Equal(0, center.B);
        Assert.Equal(128, center.A);
    }

    [Theory]
    [InlineData(255, 255, 255)]
    [InlineData(255, 0, 0)]
    [InlineData(64, 3, 1)]
    [InlineData(128, 128, 64)]
    [InlineData(1, 128, 1)]
    [InlineData(1, 127, 0)]
    [InlineData(200, 255, 200)]
    public void ScaleAlpha_RoundsToNearest(byte alpha, byte coverage, byte expected)
    {
        Assert.Equal(expected, SoftwareFluentIconRenderer.ScaleAlpha(alpha, coverage));
    }

    [Fact]
    public void ScaleAlpha_FullCoverage_IsIdentity()
    {
        for (int alpha = 0; alpha <= byte.MaxValue; alpha++)
        {
            Assert.Equal((byte)alpha, SoftwareFluentIconRenderer.ScaleAlpha((byte)alpha, 255));
        }
    }

    [Fact]
    public async Task RenderAsync_PreCancelledToken_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Renderer.RenderAsync(SquareIcon(), new FluentIconRenderRequest(24, Black, 1.0), cts.Token));
    }

    [Fact]
    public async Task RenderAsync_SameIconTwice_ProducesByteIdenticalOutput()
    {
        FluentIcon icon = SquareIcon();
        var request = new FluentIconRenderRequest(24, Black, 1.0);

        byte[] first = await RenderBytesAsync(icon, request);
        byte[] second = await RenderBytesAsync(icon, request);

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task RenderAsync_IconWithoutSubpaths_RendersFullyTransparentImage()
    {
        byte[] emptyPath = new FluentIconPathWriter().ToArray();
        var icon = new FluentIcon("Empty", FluentIconStyle.Regular, 24, emptyPath);

        DecodedPng image = DecodeRgba(await RenderBytesAsync(icon, new FluentIconRenderRequest(24, Black, 1.0)));

        Assert.Equal((24, 24), (image.Width, image.Height));
        for (int i = 3; i < image.Rgba.Length; i += 4)
        {
            Assert.Equal(0, image.Rgba[i]);
        }
    }
}
