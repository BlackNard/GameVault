using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoLinesTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(18, 1)]
    [InlineData(50, 2)]
    [InlineData(10_000, 12)]
    public void TypingShowsOneLetterEveryEighteenMilliseconds(int milliseconds, int letters) =>
        Assert.Equal(letters, TypingRules.Visible(TimeSpan.FromMilliseconds(milliseconds), 12));

    [Fact]
    public void GeemoNamesTheGame()
    {
        Assert.Equal("Frostpunk is waiting when you are.", GeemoLines.Library("Frostpunk"));
        Assert.Equal("Pick a game. I'll keep the time.", GeemoLines.Library(null));
        Assert.Equal("Frostpunk. Good choice.", GeemoLines.Game("Frostpunk", false));
        Assert.Equal("Keeping time for Frostpunk.", GeemoLines.Game("Frostpunk", true));
    }
}
