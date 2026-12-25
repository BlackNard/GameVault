using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Infrastructure.Library;

public sealed record StatisticsData(GamePlay[] Games, string[] Warnings);

/// <summary>Reads every game's recorded play, removed games included, for the statistics. Nothing is written. Hours linked from Steam are not part of it: only what Geemo recorded and the time the player added.</summary>
public sealed class StatisticsService(AppDataStore store)
{
    public async Task<StatisticsData> LoadAsync(TimeZoneInfo zone)
    {
        var snapshot = await store.InitializeAsync().ConfigureAwait(false);
        var games = new List<GamePlay>();
        var warnings = new List<string>();
        foreach (var game in snapshot.Games)
        {
            if (game.Profile.Value is not { } profile) { warnings.Add("A game's profile could not be read, so it is not counted."); continue; }
            try
            {
                var play = await ReadAsync(profile, zone).ConfigureAwait(false);
                if (play is null) { warnings.Add($"{profile.Name}: its recorded playtime could not be read, so it is not counted."); continue; }
                games.Add(play);
            }
            catch (Exception error) when (IsReadError(error)) { warnings.Add($"{profile.Name}: not counted. {error.Message}"); }
        }
        return new([.. games], [.. warnings.Distinct()]);
    }

    /// <summary>One game's play, or null when it cannot be read.</summary>
    public async Task<GamePlay?> LoadGameAsync(Guid id, TimeZoneInfo zone)
    {
        var profile = (await store.LoadProfileAsync(id).ConfigureAwait(false)).Profile.Value;
        return profile is null ? null : await ReadAsync(profile, zone).ConfigureAwait(false);
    }

    /// <summary>Only the dated play of these games, which is quick enough for the library page. Games that cannot be read are left out.</summary>
    public async Task<GamePlay[]> LoadDaysAsync(IReadOnlyList<Guid> ids, TimeZoneInfo zone)
    {
        var games = new List<GamePlay>();
        foreach (var id in ids)
        {
            try
            {
                var history = await store.LoadHistoryAsync(id, includeJournals: false).ConfigureAwait(false);
                if (history.Game.Profile.Value is { } profile && history.Game.Statistics.Value is not null)
                    games.Add(PlayStatistics.FromHistory(profile.Name, profile.IsArchived, history, zone));
            }
            catch (Exception error) when (IsReadError(error)) { }
        }
        return [.. games];
    }

    private async Task<GamePlay?> ReadAsync(GameProfile profile, TimeZoneInfo zone)
    {
        var id = profile.Id;
        // Session journals are not read: the figures come from the recorded sessions, which stays quick with years of play.
        var history = await store.LoadHistoryAsync(id, includeJournals: false).ConfigureAwait(false);
        if (history.Game.Statistics.Value is null) return null;
        var genres = (await store.LoadMetadataAsync(id).ConfigureAwait(false)).Value?.Get(MetadataField.Genres)?.Items;
        var completed = (await store.LoadCompletionAsync(id).ConfigureAwait(false)).Value?.CompletedAt;
        var stars = (await store.LoadRatingAsync(id).ConfigureAwait(false)).Value?.HalfStars ?? 0;
        var detail = (await store.LoadStatusDetailAsync(id).ConfigureAwait(false)).Value?.Detail;
        var runs = (await store.LoadPlaythroughsAsync(id).ConfigureAwait(false)).Value?.Runs ?? [];
        var play = await Task.Run(() => PlayStatistics.FromHistory(profile.Name, profile.IsArchived, history, zone)).ConfigureAwait(false);
        return play with
        {
            Genres = genres, Status = profile.Status, Detail = detail, HalfStars = stars,
            FinishedRuns = [.. runs.Where(r => r.Outcome == PlaythroughOutcome.Completed && r.Finished is not null).Select(r => r.Finished!.Value)],
            CompletedOn = completed is { } at ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime) : null
        };
    }

    private static bool IsReadError(Exception error) => error is IOException or UnauthorizedAccessException or OverflowException or InvalidOperationException;
}
