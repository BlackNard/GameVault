using GameVault.Core;
using Xunit;

namespace GameVault.Tests;

public sealed class TextDirectionTests
{
    [Theory]
    [InlineData("The game starts well", false)]
    [InlineData("اللعبة تبدأ بشعور جيد", true)]
    [InlineData("لعبة طفلة ترمز إلى البراءة.", true)]
    [InlineData("A child's toy.", false)]
    [InlineData("1. Diana ترمز إلى المستقبل والبراءة", true)]
    [InlineData("The word بيت means home in this chapter", false)]
    [InlineData("שלום עולם", true)]
    public void The_script_most_letters_are_in_decides_the_side(string text, bool rightToLeft) =>
        Assert.Equal(rightToLeft, TextDirection.Of(text));

    [Theory]
    [InlineData("")]
    [InlineData("12 / 07 — ***")]
    [InlineData(null)]
    public void Text_without_letters_has_no_direction_of_its_own(string? text)
    {
        Assert.Null(TextDirection.Of(text));
        Assert.False(TextDirection.IsRightToLeft(text));
    }
}
