using MauiIcons.Fluent.Internal;

namespace MauiIcons.Fluent.Tests;

public class FluentIconSvgPathTests
{
    [Fact]
    public void ToSvgPath_WritesAllCommandsAbsolute()
    {
        var data = new FluentIconPathWriter()
            .MoveTo(1, 2)
            .LineTo(3.5f, 4)
            .QuadTo(5, 6, 7, 8)
            .CubicTo(9, 10, 11, 12.25f, 13, 14)
            .Close()
            .ToArray();

        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, data);

        Assert.Equal("M 1 2 L 3.5 4 Q 5 6 7 8 C 9 10 11 12.25 13 14 Z", icon.ToSvgPath());
    }

    [Fact]
    public void ToSvgPath_RoundsToThreeDecimalsWithoutTrailingZeros()
    {
        // 1/64 units: 1 is 0.015625, which rounds to 0.016 at three decimals.
        var data = new FluentIconPathWriter()
            .MoveTo(1f / 64f, 2f)
            .Close()
            .ToArray();

        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, data);

        Assert.Equal("M 0.016 2 Z", icon.ToSvgPath());
    }

    [Fact]
    public void ToSvgPath_EmptyPathYieldsEmptyString()
    {
        var icon = new FluentIcon("Empty", FluentIconStyle.Regular, 24, new FluentIconPathWriter().ToArray());

        Assert.Equal(string.Empty, icon.ToSvgPath());
    }

    [Fact]
    public void ToSvgPath_IsCached()
    {
        var data = new FluentIconPathWriter().MoveTo(1, 1).LineTo(2, 2).ToArray();
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, data);

        Assert.Same(icon.ToSvgPath(), icon.ToSvgPath());
    }

    [Fact]
    public void GetCommands_ReturnsDecodedCommandsAndIsCached()
    {
        var data = new FluentIconPathWriter().MoveTo(1, 2).Close().ToArray();
        var icon = new FluentIcon("Test", FluentIconStyle.Regular, 24, data);

        var commands = icon.GetCommands();

        Assert.Equal(
            [PathCommand.MoveTo(1, 2), PathCommand.Close()],
            commands);
        Assert.Same(commands, icon.GetCommands());
    }
}
