using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoTourTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTourVisitsEveryPlaceWithSomethingToSayAndAWayOn(bool updating)
    {
        var stops = GeemoTour.Script(updating);
        Assert.Equal([TourPlace.Centre, TourPlace.Library, TourPlace.Backups, TourPlace.Journal, TourPlace.Settings, TourPlace.Settings, TourPlace.Centre], stops.Select(s => s.Place));
        Assert.All(stops, s =>
        {
            Assert.NotEmpty(s.Line);
            Assert.Contains(s.Replies, r => r.Action is TourAction.Next or TourAction.Finish or TourAction.AddGame);
            Assert.DoesNotContain("GameVault", s.Line + string.Concat(s.Replies.Select(r => r.Text + r.Answer)));
        });
        Assert.Equal(TourAction.Finish, stops[^1].Replies[^1].Action);
    }

    [Fact]
    public void SomeoneUpdatingHearsOfTheMakeoverAndSomeoneNewIsOfferedAFirstGame()
    {
        Assert.Contains("makeover", GeemoTour.Script(updating: true)[0].Line);
        Assert.DoesNotContain("makeover", GeemoTour.Script(updating: false)[0].Line);
        Assert.Contains(GeemoTour.Script(updating: false)[^1].Replies, r => r.Action == TourAction.AddGame);
        Assert.DoesNotContain(GeemoTour.Script(updating: true)[^1].Replies, r => r.Action == TourAction.AddGame);
    }

    [Fact]
    public void EveryThemeHeOffersExists() =>
        Assert.All(GeemoTour.Script(false).SelectMany(s => s.Replies).Where(r => r.Action == TourAction.Theme),
            r => Assert.Contains(ThemeCatalog.All, t => t.Id == r.Value));
}
