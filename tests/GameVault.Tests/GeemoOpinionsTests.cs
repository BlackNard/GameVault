using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoOpinionsTests
{
    [Theory]
    [InlineData(0.95)]
    [InlineData(0.6)]
    [InlineData(0.3)]
    [InlineData(0.12)]
    [InlineData(0.05)]
    [InlineData(0.005)]
    public void EverySizeOfSliceGetsAShortPlainOpinionWithoutTheOldName(double share)
    {
        for (var pick = 0; pick < 4; pick++)
        {
            var line = GeemoOpinions.OnShare("Resident Evil 2", share, rank: 0, pick);
            Assert.InRange(line.Length, 8, 70);
            Assert.DoesNotContain("GameVault", line, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void BiggerSlicesGetDifferentWordsThanSmallOnes()
    {
        var all = new[] { 0.95, 0.6, 0.3, 0.12, 0.05, 0.005 }.Select(s => GeemoOpinions.OnShare("A", s, 0, 0)).ToArray();
        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Fact]
    public void TheOpinionStaysTheSameForTheSameGame()
    {
        Assert.Equal(GeemoOpinions.Pick("TEKKEN 8"), GeemoOpinions.Pick("TEKKEN 8"));
        Assert.Equal(GeemoOpinions.OnShare("X", 0.3, 1, GeemoOpinions.Pick("X")), GeemoOpinions.OnShare("X", 0.3, 1, GeemoOpinions.Pick("X")));
    }

    [Theory]
    [InlineData(2, 3600, false)]
    [InlineData(9, 900, false)]
    [InlineData(15, 900, true)]
    [InlineData(21, 900, false)]
    [InlineData(5, 0, false)]
    public void EveryHourGetsAnOpinion(int hour, long seconds, bool busiest)
    {
        var line = GeemoOpinions.OnHour(hour, seconds, busiest);
        Assert.InRange(line.Length, 8, 70);
        Assert.DoesNotContain("GameVault", line, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void QuietAndBusiestHoursAreToldApart()
    {
        Assert.NotEqual(GeemoOpinions.OnHour(10, 0, false), GeemoOpinions.OnHour(10, 900, false));
        Assert.NotEqual(GeemoOpinions.OnHour(10, 900, true), GeemoOpinions.OnHour(10, 900, false));
    }
}
