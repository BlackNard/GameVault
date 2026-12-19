using System.IO;
using GameVault.Core;
using GameVault.Infrastructure.Library;
using GameVault.Infrastructure.Storage;

namespace GameVault.App;

// The year recap (issue #117): slides over the whole window, a notice in December and January, and the entry points.
public partial class MainWindow
{
    private const string RecapIdPrefix = "recap:";

    /// <summary>Opens the recap of <paramref name="year"/>, or of the newest year with play.</summary>
    private async Task ShowRecapAsync(int? year = null)
    {
        if (!CanShowWhatsNew()) return;
        try
        {
            var data = await Task.Run(() => new StatisticsService(store, SteamHoursLinks).LoadAsync(TimeZoneInfo.Local));
            var today = DateOnly.FromDateTime(DateTime.Now);
            var chosen = year ?? YearRecap.Years(data.Games, today).Cast<int?>().FirstOrDefault();
            if (chosen is not { } shown) { ShowToast("No recap yet", "Play a game from GameVault and its recap appears here."); return; }
            var slides = YearRecap.Slides(data.Games, shown, today);
            if (slides.Length == 0) { ShowToast($"No play recorded in {shown}", "There is nothing to look back on for that year."); return; }
            if (!CanShowWhatsNew()) return;
            RecapSeen.Write(paths.Root, shown);
            notices.Remove(RecapIdPrefix + shown);
            editorOpen = true; UpdateButtons();
            try
            {
                var view = new RecapView(settings.Theme, slides, CoverOf);
                SoundPlayback.App.Play(GameVault.Core.GeemoSound.Recap);
                recapOpen = true; UpdateNowPlaying();
                await ShowInlineEditorAsync(view, h => view.Completed += h, h => view.Completed -= h);
            }
            finally { editorOpen = false; recapOpen = false; CompleteInlineEditor(); UpdateButtons(); ContinueDeferredQuit(); }
        }
        catch (Exception error) when (IsExpected(error) || error is IOException) { ShowToast("The recap could not be shown", error.Message, true); }
    }

    private string? CoverOf(Guid game)
    {
        try { return Path.Combine(ProfileFolders.Resolve(paths, game), "cover.png"); }
        catch (Exception error) when (IsExpected(error)) { return null; }
    }

    /// <summary>In December and January, once: a notice that last year's recap is ready. Reading the play history only happens in those months.</summary>
    private async Task CheckRecapNoticeAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (today.Month is not (12 or 1)) return;
        try
        {
            var seen = RecapSeen.Read(paths.Root);
            var data = await Task.Run(() => new StatisticsService(store, SteamHoursLinks).LoadAsync(TimeZoneInfo.Local));
            if (stoppingObservation || YearRecap.AnnounceYear(data.Games, today, seen) is not { } year) return;
            PostNotice(new Notice(RecapIdPrefix + year, NoticeKind.Recap, $"Your {year} recap is ready", "A look back at your year in games.", DateTimeOffset.UtcNow, false, "Open"),
                () => _ = ShowRecapAsync(year));
        }
        catch (Exception error) when (IsExpected(error) || error is IOException) { Infrastructure.Diagnostics.AppLog.Warn("The recap notice could not be prepared: " + error.GetType().Name); }
    }
}
