using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoStageTests
{
    [Fact]
    public void OnlyOneGeemoIsOnStageAndTheOneNearestTheWordsWins()
    {
        Assert.Equal(-1, GeemoStage.Winner([]));
        Assert.Equal(-1, GeemoStage.Winner([(0, false), (3, false)]));
        Assert.Equal(0, GeemoStage.Winner([(0, true), (1, false)]));                 // the side bar, when the page has none
        Assert.Equal(1, GeemoStage.Winner([(0, true), (1, true)]));                  // a page's own screen
        Assert.Equal(2, GeemoStage.Winner([(0, true), (1, true), (3, true)]));       // a tip over both
        Assert.Equal(1, GeemoStage.Winner([(0, true), (2, true), (2, true)]));       // equals: the first stays
    }
}
