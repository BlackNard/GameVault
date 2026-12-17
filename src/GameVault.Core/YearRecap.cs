using System.Globalization;

namespace GameVault.Core;

public enum RecapKind { Title, Time, TopGame, TopGames, Months, Streak, Habits, Milestones, Closing }

public sealed record RecapBar(string Label, double Fraction, string Value);

/// <summary>One slide of the year recap: a short heading, one big thing, a line or two under it, optionally bars and a game whose cover is shown.</summary>
public sealed record RecapSlide(RecapKind Kind, string Heading, string Big, string Caption, RecapBar[] Bars, Guid? CoverGameId = null);

/// <summary>The year recap (issue #117): a look back at one year, told only from the play GameVault recorded. Slides with nothing to say are left out.</summary>
public static class YearRecap
{
    private const int TopShown = 5, CompletedShown = 5;

    /// <summary>Years with recorded play, newest first (undated time belongs to no year).</summary>
    public static int[] Years(IReadOnlyList<GamePlay> games, DateOnly today) =>
        [.. games.SelectMany(g => g.Days).Where(d => d.Seconds > 0 && d.Date.Year <= today.Year).Select(d => d.Date.Year).Distinct().OrderDescending()];

    /// <summary>The year to announce: in December the year that is ending, in January the year that just ended, once, when it has play.</summary>
    public static int? AnnounceYear(IReadOnlyList<GamePlay> games, DateOnly today, int? seenYear)
    {
        int? year = today.Month == 12 ? today.Year : today.Month == 1 ? today.Year - 1 : null;
        return year is { } y && (seenYear is null || seenYear < y) && Years(games, today).Contains(y) ? y : null;
    }

    public static RecapSlide[] Slides(IReadOnlyList<GamePlay> games, int year, DateOnly today, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        var range = PlayStatistics.YearRange(new(year, 1, 1));
        var stats = PlayStatistics.Summarize(games, range);
        if (stats.Seconds <= 0) return [];
        var slides = new List<RecapSlide>
        {
            new(RecapKind.Title, $"Your {year} in games", year.ToString(culture), "Use the arrow keys or the buttons to go through it.", []),
            new(RecapKind.Time, "Time played", Duration(stats.Seconds),
                $"across {Plural(stats.DaysPlayed, "day")} and {Plural(stats.Games, "game")} · {Plural(stats.Sessions, "session")}", [])
        };

        var top = stats.Top[0];
        var played = games.First(g => g.GameId == top.GameId);
        slides.Add(new(RecapKind.TopGame, "Your most played game", top.Name, $"{Duration(top.Seconds)} · {Plural(played.SessionDates.Count(d => d.Year == year), "session")}", [], top.GameId));

        if (stats.Top.Length > 1)
            slides.Add(new(RecapKind.TopGames, "Your top games", "", "",
                [.. stats.Top.Take(TopShown).Select(g => new RecapBar(g.Name, (double)g.Seconds / top.Seconds, Duration(g.Seconds)))]));

        var inYear = games.Select(g => g with { Days = [.. g.Days.Where(d => d.Date.Year == year)] }).ToArray();
        var months = Enumerable.Range(1, 12).Select(m => inYear.SelectMany(g => g.Days).Where(d => d.Date.Month == m).Sum(d => d.Seconds)).ToArray();
        var busiest = months.Max();
        if (busiest > 0)
        {
            var month = Array.IndexOf(months, busiest) + 1;
            slides.Add(new(RecapKind.Months, "Your busiest month", new DateTime(year, month, 1).ToString("MMMM", culture), $"{Duration(busiest)} that month",
                [.. months.Select((s, i) => new RecapBar(culture.DateTimeFormat.GetAbbreviatedMonthName(i + 1), (double)s / busiest, s > 0 ? Duration(s) : ""))]));
        }

        var streak = PlayStatistics.Streaks(inYear, range.To);
        var insight = PlayStatistics.Insight(games, range);
        string Day(DateOnly date) => date.ToString("d MMM", culture);
        var session = insight.LongestSeconds > 0 && insight.LongestGame is not null ? (Text: $"{Duration(insight.LongestSeconds)} of {insight.LongestGame} on {Day(insight.LongestOn!.Value)}", Seconds: insight.LongestSeconds) : default;
        if (streak.Longest >= 2)
            slides.Add(new(RecapKind.Streak, "Your longest streak", $"{streak.Longest} days in a row",
                $"From {Day(streak.LongestStart!.Value)} to {Day(streak.LongestEnd!.Value)}" + (session.Text is null ? "" : $" · longest session {session.Text}"), []));
        else if (session.Text is not null)
            slides.Add(new(RecapKind.Streak, "Your longest session", Duration(session.Seconds), $"Your longest session, in {insight.LongestGame} on {Day(insight.LongestOn!.Value)}", []));

        AddHabits(slides, games, range, culture);

        var genre = PlayStatistics.GenreShares(games, range).FirstOrDefault(s => s.Name != "Unknown genre")?.Name;
        var completed = insight.Completed;
        if (insight.NewGames > 0 || completed.Length > 0 || genre is not null)
        {
            var big = insight.NewGames > 0 ? Plural(insight.NewGames, "new game") : completed.Length > 0 ? $"{completed.Length} completed" : genre!;
            var lines = new List<string>();
            if (completed.Length > 0)
                lines.Add("Completed: " + string.Join(", ", completed.Take(CompletedShown)) + (completed.Length > CompletedShown ? $" and {completed.Length - CompletedShown} more" : ""));
            if (genre is not null && !(insight.NewGames == 0 && completed.Length == 0)) lines.Add("Top genre: " + genre);
            slides.Add(new(RecapKind.Milestones, "Along the way", big, insight.NewGames == 0 && completed.Length == 0 ? "Your top genre" : string.Join("\n", lines), []));
        }

        var undated = games.Sum(g => g.UndatedSeconds) > 0;
        slides.Add(new(RecapKind.Closing, $"That was {year}", "Thanks for playing", "Made on this PC from the play GameVault recorded." +
            (undated ? " Time with no date (Steam hours, added time) is not counted." : ""), []));
        return [.. slides];
    }

    private static void AddHabits(List<RecapSlide> slides, IReadOnlyList<GamePlay> games, (DateOnly From, DateOnly To) range, CultureInfo culture)
    {
        var hours = PlayStatistics.Hours(games, range);
        // Night runs from 22:00 to 05:59, so it is two stretches of the clock.
        long[] parts = [hours[6..12].Sum(), hours[12..18].Sum(), hours[18..22].Sum(), hours[22..24].Sum() + hours[0..6].Sum()];
        var most = parts.Max();
        if (most <= 0) return;
        string[] labels = ["Morning", "Afternoon", "Evening", "Night"], names = ["Early bird", "Daytime player", "Evening gamer", "Night owl"],
            when = ["in the morning", "in the afternoon", "in the evening", "at night"];
        var part = Array.IndexOf(parts, most);
        var weekdays = PlayStatistics.Weekdays(games, range);
        var day = (DayOfWeek)Array.IndexOf(weekdays, weekdays.Max());
        slides.Add(new(RecapKind.Habits, "When you play", names[part], $"Most of your time was {when[part]}. Your favourite day is {culture.DateTimeFormat.GetDayName(day)}.",
            [.. parts.Select((s, i) => new RecapBar(labels[i], (double)s / most, s > 0 ? Duration(s) : ""))]));
    }

    private static string Plural(int count, string word) => $"{count} {word}{(count == 1 ? "" : "s")}";

    /// <summary>"45 minutes", "5 h 30 min", "142 hours": short and rounded, for reading rather than for adding up.</summary>
    public static string Duration(long seconds)
    {
        var minutes = seconds <= 0 ? 0 : Math.Max(1, (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero));
        if (minutes < 60) return Plural(minutes, "minute");
        var hours = minutes / 60;
        if (hours >= 10) return $"{(long)Math.Round(seconds / 3600.0, MidpointRounding.AwayFromZero)} hours";
        return minutes % 60 == 0 ? $"{hours} h" : $"{hours} h {minutes % 60} min";
    }
}
