using GameVault.Core;
using Xunit;

namespace GameVault.Tests;

public sealed class TextDirectionTests
{
    [Theory]
    [InlineData("The game starts well", false)]
    [InlineData("اللعبة تبدأ بشعور جيد", true)]
    [InlineData("  12. اللعبة", true)]
    [InlineData("Level 3 اللعبة", false)]
    [InlineData("שלום", true)]
    [InlineData("", false)]
    [InlineData("123 !?", false)]
    public void The_first_letter_decides_the_side(string text, bool rightToLeft) =>
        Assert.Equal(rightToLeft, TextDirection.IsRightToLeft(text));

    [Fact]
    public void Nothing_is_right_to_left_without_text() => Assert.False(TextDirection.IsRightToLeft(null));
}
