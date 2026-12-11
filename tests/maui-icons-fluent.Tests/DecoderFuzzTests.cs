using System.Diagnostics;
using System.Text;
using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class DecoderFuzzTests
{
    private const string ParserAlphabet = "MmLlHhVvCcSsQqTtAaZz0123456789.-+eE ,\t\nX";

    [Fact]
    public void Reader_RandomBytes_OnlyInvalidDataException()
    {
        var random = new Random(7);

        for (var i = 0; i < 20_000; i++)
        {
            var data = new byte[random.Next(0, 65)];
            random.NextBytes(data);

            if (data.Length > 0 && i % 2 == 0)
            {
                data[0] = FluentIconPathWriter.Version;
            }

            AssertReaderThrowsOnlyInvalidData(data);
        }
    }

    [Fact]
    public void Reader_MutatedValidData_OnlyInvalidDataException()
    {
        var valid = new FluentIconPathWriter()
            .MoveTo(1, 2)
            .LineTo(3.5f, -4.25f)
            .QuadTo(5, 6, 7, 8.125f)
            .CubicTo(9, 10, 11.5f, 12, 13, 14)
            .Close()
            .ToArray();

        // Every truncation, including the empty prefix.
        for (var length = 0; length < valid.Length; length++)
        {
            AssertReaderThrowsOnlyInvalidData(valid[..length]);
        }

        // Every byte position with every replacement value.
        for (var position = 0; position < valid.Length; position++)
        {
            for (var value = 0; value < 256; value++)
            {
                var mutated = (byte[])valid.Clone();
                mutated[position] = (byte)value;
                AssertReaderThrowsOnlyInvalidData(mutated);
            }
        }

        // Random multi-byte corruption.
        var random = new Random(13);
        for (var i = 0; i < 5_000; i++)
        {
            var mutated = (byte[])valid.Clone();
            var flips = random.Next(1, 4);
            for (var f = 0; f < flips; f++)
            {
                mutated[random.Next(mutated.Length)] ^= (byte)random.Next(1, 256);
            }

            AssertReaderThrowsOnlyInvalidData(mutated);
        }
    }

    [Fact]
    public void Parser_RandomStrings_OnlyFormatException()
    {
        var random = new Random(11);

        for (var i = 0; i < 20_000; i++)
        {
            var chars = new char[random.Next(0, 41)];
            for (var c = 0; c < chars.Length; c++)
            {
                chars[c] = ParserAlphabet[random.Next(ParserAlphabet.Length)];
            }

            var input = new string(chars);

            try
            {
                SvgPathParser.Parse(input);
            }
            catch (FormatException ex)
            {
                Assert.True(
                    ex.Message.Contains("at index", StringComparison.Ordinal),
                    $"FormatException without an index for input \"{Escape(input)}\": {ex.Message}");
            }
            catch (Exception ex)
            {
                Assert.Fail($"Unexpected {ex.GetType().FullName} for input \"{Escape(input)}\": {ex.Message}");
            }
        }
    }

    [Fact]
    public void Parser_Completes_InBoundedTime()
    {
        var builder = new StringBuilder("M0 0");
        while (builder.Length + "L1 1 ".Length <= 200_000)
        {
            builder.Append("L1 1 ");
        }

        var path = builder.ToString();
        var stopwatch = Stopwatch.StartNew();

        var commands = SvgPathParser.Parse(path);

        stopwatch.Stop();
        Assert.Equal(1 + 39_999, commands.Count);
        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(2),
            $"Parsing a {path.Length}-character path took {stopwatch.Elapsed.TotalMilliseconds:F0} ms.");
    }

    private static void AssertReaderThrowsOnlyInvalidData(byte[] data)
    {
        try
        {
            FluentIconPathReader.Read(data.AsSpan());
        }
        catch (InvalidDataException)
        {
            // Expected rejection of malformed input.
        }
        catch (Exception ex)
        {
            Assert.Fail($"Unexpected {ex.GetType().FullName} for data {Convert.ToHexString(data)}: {ex.Message}");
        }
    }

    private static string Escape(string input) =>
        input.Replace("\t", "\\t", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
}
