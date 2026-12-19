using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoTipsTests
{
    private static readonly TipContext All = new(SoundsOn: true, ClickSounds: true, PixelTheme: true);

    [Fact]
    public void EveryTipIsShortAndPointsAtARealSetting()
    {
        Assert.Equal(GeemoTips.All.Length, GeemoTips.All.Select(t => t.Id).Distinct().Count());
        foreach (var tip in GeemoTips.All)
        {
            Assert.InRange(tip.Line.Length, 10, 90);
            Assert.Contains(SettingsCatalog.Entries, e => e.Target == tip.Setting);
        }
    }

    [Fact]
    public void TheClickTipComesOnlyAfterClicksAndOthersOnlyOnce()
    {
        Assert.Equal("clicks", GeemoTips.Next([], All, afterClicks: true)!.Id);
        Assert.Null(GeemoTips.Next(["clicks"], All, afterClicks: true));
        var seen = new List<string>();
        while (GeemoTips.Next(seen, All, false) is { } tip) { Assert.DoesNotContain(tip.Id, seen); Assert.NotEqual("clicks", tip.Id); seen.Add(tip.Id); }
        Assert.Equal(GeemoTips.All.Length - 1, seen.Count);
    }

    [Fact]
    public void TipsThatDoNotApplyAreLeftOut()
    {
        var quiet = new TipContext(SoundsOn: false, ClickSounds: true, PixelTheme: false);
        Assert.Null(GeemoTips.Next([], quiet, afterClicks: true));
        var seen = new List<string>();
        while (GeemoTips.Next(seen, quiet, false) is { } tip) seen.Add(tip.Id);
        Assert.DoesNotContain("volume", seen);
        Assert.DoesNotContain("text-font", seen);
    }

    [Fact]
    public void ADocumentFromElsewhereIsRefused()
    {
        Assert.True(TipsDocument.IsValid(TipsDocument.Empty));
        Assert.False(TipsDocument.IsValid(TipsDocument.Empty with { SchemaVersion = 2 }));
        Assert.False(TipsDocument.IsValid(new TipsDocument(1, false, null!)));
    }

    [Fact]
    public void GeemoIsCheekyNowAndThenAndNeverRepeatsAJokeInARow()
    {
        foreach (var moment in Enum.GetValues<GeemoMoment>())
        {
            var voice = new GeemoVoice(seed: 3);
            var lines = Enumerable.Range(0, 24).Select(_ => voice.Say(moment, "Frostpunk")).ToList();
            Assert.All(lines, l => Assert.InRange(l.Length, 5, 90));
            var jokes = lines.Where(l => GeemoVoice.IsCheeky(moment, l, "Frostpunk")).ToList();
            Assert.Equal(6, jokes.Count);                      // one in four
            Assert.True(jokes.Zip(jokes.Skip(1)).All(p => p.First != p.Second), moment + " told the same joke twice");
        }
    }

    [Fact]
    public void TheNameIsInEveryLineAboutAGame()
    {
        var voice = new GeemoVoice(seed: 0);
        foreach (var moment in new[] { GeemoMoment.InfoAdded, GeemoMoment.SavesFound })
            for (var i = 0; i < 8; i++) Assert.Contains("Frostpunk", voice.Say(moment, "Frostpunk"));
    }
}
