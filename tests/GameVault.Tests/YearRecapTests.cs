using System.Globalization;
using GameVault.Core;

namespace GameVault.Tests;

/// <summary>The year recap (issue #117): what each slide says, which slides are skipped and when the notice appears.</summary>
public sealed class YearRecapTests
{
    private static readonly CultureInfo En = CultureInfo.InvariantCulture;
    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    private static GamePlay Game(string name, long undated = 0, string[]? genres = null, DateOnly? completed = null, params (DateTime Start, long Seconds)[] sessions)
    {
        var spans = sessions.Select(s => new PlaySpan(s.Start, s.Seconds)).ToArray();
        var days = spans.GroupBy(s => DateOnly.FromDateTime(s.Start)).Select(g => new ActivityBucket(g.Key, g.Sum(s => s.Seconds))).ToArray();
        return new(Guid.NewGuid(), name, false, days, [.. spans.Select(s => DateOnly.FromDateTime(s.Start))], undated, spans, genres, GameStatus.Playing, completed);
    }

    private const long Hour = 3600;

    /// <summary>A: three late evenings in a row in March (6 h). B: one morning in July (1 h). C: played in 2025 and once in 2026.</summary>
    private static GamePlay[] Year()
    {
        var a = Game("A", genres: ["RPG"], completed: D(2026, 5, 1), sessions: [(new(2026, 3, 4, 22, 0, 0), 2 * Hour), (new(2026, 3, 5, 22, 0, 0), 2 * Hour), (new(2026, 3, 6, 22, 0, 0), 2 * Hour)]);
        var b = Game("B", sessions: [(new(2026, 7, 10, 9, 0, 0), Hour)]);
        var c = Game("C", sessions: [(new(2025, 12, 31, 12, 0, 0), Hour), (new(2026, 1, 2, 12, 0, 0), 600)]);
        return [a, b, c];
    }

    private static RecapSlide Of(RecapSlide[] slides, RecapKind kind) => Assert.Single(slides, s => s.Kind == kind);

    [Fact]
    public void YearsAreThoseWithPlayNewestFirst()
    {
        Assert.Equal([2026, 2025], YearRecap.Years(Year(), D(2026, 12, 17)));
        Assert.Empty(YearRecap.Years([Game("X", undated: 9999)], D(2026, 12, 17)));        // undated time has no year
    }

    [Fact]
    public void AYearWithNoPlayHasNoSlides() => Assert.Empty(YearRecap.Slides(Year(), 2019, D(2026, 12, 17), En));

    [Fact]
    public void ThePlayedYearTellsItsStoryInOrder()
    {
        var slides = YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En);
        Assert.Equal([RecapKind.Title, RecapKind.Time, RecapKind.TopGame, RecapKind.TopGames, RecapKind.Months, RecapKind.Streak, RecapKind.Habits, RecapKind.Milestones, RecapKind.Closing],
            slides.Select(s => s.Kind));
        Assert.Equal("Your 2026 in games", slides[0].Heading);
        Assert.Equal("2026", slides[0].Big);
    }

    [Fact]
    public void TimePlayedCountsTheYearOnly()
    {
        var time = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.Time);
        Assert.Equal("7 h 10 min", time.Big);                                           // 6 h + 1 h + 10 min; the 2025 hour is not counted
        Assert.Equal("across 5 days and 3 games · 5 sessions", time.Caption);
    }

    [Fact]
    public void TheMostPlayedGameShowsItsCover()
    {
        var games = Year();
        var top = Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.TopGame);
        Assert.Equal("A", top.Big);
        Assert.Equal("6 h · 3 sessions", top.Caption);
        Assert.Equal(games[0].GameId, top.CoverGameId);
    }

    [Fact]
    public void TheTopGamesAreBarsRelativeToTheFirst()
    {
        var bars = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.TopGames).Bars;
        Assert.Equal(["A", "B", "C"], bars.Select(b => b.Label));
        Assert.Equal(1.0, bars[0].Fraction);
        Assert.Equal(1.0 / 6, bars[1].Fraction, 5);
        Assert.Equal("6 h", bars[0].Value);
    }

    [Fact]
    public void ASingleGameHasNoTopGamesSlide()
    {
        var slides = YearRecap.Slides([Year()[0]], 2026, D(2026, 12, 17), En);
        Assert.DoesNotContain(slides, s => s.Kind == RecapKind.TopGames);
        Assert.Contains(slides, s => s.Kind == RecapKind.TopGame);
    }

    [Fact]
    public void TheBusiestMonthComesWithAChartOfTwelve()
    {
        var months = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.Months);
        Assert.Equal("March", months.Big);
        Assert.Equal("6 h", months.Caption.Split(' ')[0] + " " + months.Caption.Split(' ')[1]);
        Assert.Equal(12, months.Bars.Length);
        Assert.Equal(["Jan", "Feb", "Mar"], months.Bars.Take(3).Select(b => b.Label));
        Assert.Equal(1.0, months.Bars[2].Fraction);
        Assert.Equal(0.0, months.Bars[3].Fraction);
        Assert.Equal("", months.Bars[3].Value);
    }

    [Fact]
    public void TheStreakAndTheLongestSessionShareASlide()
    {
        var streak = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.Streak);
        Assert.Equal("3 days in a row", streak.Big);
        Assert.Equal("From 4 Mar to 6 Mar · longest session 2 h of A on 4 Mar", streak.Caption);
    }

    [Fact]
    public void WithoutAStreakOnlyTheSessionIsTold()
    {
        var games = new[] { Game("A", sessions: [(new(2026, 3, 4, 22, 0, 0), Hour), (new(2026, 8, 9, 22, 0, 0), 3 * Hour)]) };
        var streak = Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.Streak);
        Assert.Equal("3 h", streak.Big);
        Assert.Equal("Your longest session, in A on 9 Aug", streak.Caption);
    }

    [Theory]
    [InlineData(2, "Night owl", "at night")]
    [InlineData(8, "Early bird", "in the morning")]
    [InlineData(14, "Daytime player", "in the afternoon")]
    [InlineData(19, "Evening gamer", "in the evening")]
    public void WhenYouPlayNamesTheKindOfPlayer(int hour, string name, string when)
    {
        var games = new[] { Game("A", sessions: [(new(2026, 3, 6, hour, 0, 0), 30 * 60)]) };      // 6 March 2026 is a Friday
        var habits = Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.Habits);
        Assert.Equal(name, habits.Big);
        Assert.Equal($"Most of your time was {when}. Your favourite day is Friday.", habits.Caption);
        Assert.Equal(["Morning", "Afternoon", "Evening", "Night"], habits.Bars.Select(b => b.Label));
        Assert.Equal(1.0, habits.Bars.Max(b => b.Fraction));
    }

    [Fact]
    public void NewAndCompletedGamesAndTheGenreMakeTheMilestones()
    {
        var milestones = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.Milestones);
        Assert.Equal("2 new games", milestones.Big);                                    // C was first played in 2025
        Assert.Equal("Completed: A\nTop genre: RPG", milestones.Caption);
    }

    [Fact]
    public void MilestonesAreSkippedWhenThereIsNothingToSay()
    {
        var games = new[] { Game("A", sessions: [(new(2025, 3, 4, 22, 0, 0), Hour), (new(2026, 3, 4, 22, 0, 0), Hour)]) };
        Assert.DoesNotContain(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), s => s.Kind == RecapKind.Milestones);
    }

    [Fact]
    public void ManyCompletionsAreShortened()
    {
        var games = Enumerable.Range(1, 7).Select(i => Game("G" + i, completed: D(2026, 2, i), sessions: [(new(2026, 2, i, 10, 0, 0), Hour)])).ToArray();
        var milestones = Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.Milestones);
        Assert.Equal("7 new games", milestones.Big);
        Assert.StartsWith("Completed: G1, G2, G3, G4, G5 and 2 more", milestones.Caption);
    }

    [Fact]
    public void TheClosingSaysSteamHoursAreLeftOutOnlyWhenThereAreSome()
    {
        var without = Of(YearRecap.Slides(Year(), 2026, D(2026, 12, 17), En), RecapKind.Closing);
        Assert.DoesNotContain("Steam", without.Caption);
        var games = Year().Select(g => g with { UndatedSeconds = 5 * Hour }).ToArray();
        Assert.Contains("Time with no date (Steam hours, added time) is not counted.", Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.Closing).Caption);
    }

    [Fact]
    public void SingularWordsAreUsed()
    {
        var games = new[] { Game("A", sessions: [(new(2026, 3, 4, 22, 0, 0), 30 * 60)]) };
        Assert.Equal("across 1 day and 1 game · 1 session", Of(YearRecap.Slides(games, 2026, D(2026, 12, 17), En), RecapKind.Time).Caption);
    }

    [Theory]
    [InlineData(0, "0 minutes")]
    [InlineData(29, "1 minute")]
    [InlineData(60, "1 minute")]
    [InlineData(45 * 60, "45 minutes")]
    [InlineData(3600, "1 h")]
    [InlineData(5 * 3600 + 30 * 60, "5 h 30 min")]
    [InlineData(10 * 3600 + 1799, "10 hours")]
    [InlineData(142 * 3600 + 1800, "143 hours")]
    public void DurationsReadShort(long seconds, string text) => Assert.Equal(text, YearRecap.Duration(seconds));

    [Theory]
    [InlineData(2026, 12, 1, null, 2026)]
    [InlineData(2026, 12, 31, null, 2026)]
    [InlineData(2027, 1, 15, null, 2026)]
    [InlineData(2026, 11, 30, null, null)]
    [InlineData(2027, 2, 1, null, null)]
    [InlineData(2026, 12, 17, 2026, null)]
    [InlineData(2027, 1, 15, 2026, null)]
    [InlineData(2026, 12, 17, 2025, 2026)]
    public void TheNoticeComesInDecemberAndJanuaryOnceForTheYearJustPlayed(int year, int month, int day, int? seen, int? expected) =>
        Assert.Equal(expected, YearRecap.AnnounceYear(Year(), D(year, month, day), seen));

    [Fact]
    public void ThereIsNoNoticeForAYearWithoutPlay() => Assert.Null(YearRecap.AnnounceYear([Game("A", sessions: [(new(2024, 3, 4, 22, 0, 0), Hour)])], D(2026, 12, 17), null));
}
