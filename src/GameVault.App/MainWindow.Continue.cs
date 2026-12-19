using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using GameVault.Core;
using GameVault.Infrastructure.Library;

namespace GameVault.App;

// The library's banner (issue #125): the game played last with Play or Stop, its save status, and the last seven days of play.
public partial class MainWindow
{
    private sealed record WeekKey(DateOnly Today, long Seconds, DateTimeOffset? Latest);

    private LibraryGame? continueGame;
    private WeekKey? weekKey;
    private int continueSavesRevision;

    private LibraryItemView? ContinueItem => continueGame is { } game ? libraryRows.GetValueOrDefault(game.Id) : null;

    private void UpdateContinueRow()
    {
        if (ContinueRow is null) return;
        // The status tabs keep the banner, so they do not move under the pointer. A search needs the room, and removed games are another place.
        var shown = Search.Text.Trim().Length == 0 && RemovedFilter.IsChecked != true;
        var picked = shown
            ? ContinuePlaying.Pick(items.Where(i => i.Game.Profile is { IsArchived: false }).Select(i => i.LastPlayedAt is { } at ? new ContinuePlaying.Entry(i.Game.Id, at) : null)).Select(e => libraryRows[e.GameId]).ToArray()
            : [];
        ContinueRow.Visibility = picked.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (picked.Length == 0) return;
        var latest = picked[0];
        ContinueRow.DataContext = latest;
        ContinueList.ItemsSource = picked[1..];
        foreach (var item in picked[1..]) _ = item.LoadRailIconAsync();
        if (!ReferenceEquals(continueGame, latest.Game))
        {
            var sameGame = continueGame?.Id == latest.Game.Id;
            continueGame = latest.Game;
            if (!sameGame) { ContinueCover.Source = null; ContinueSaves.Text = ""; ContinueSavesDot.Visibility = Visibility.Collapsed; }
            _ = LoadContinueCoverAsync(latest.Game);
            _ = RefreshContinueSavesAsync();
        }
        UpdateContinuePlay();
        _ = RefreshWeekAsync();
    }

    private async Task LoadContinueCoverAsync(LibraryGame game)
    {
        System.Windows.Media.ImageSource? cover = null;
        try { if (game.CoverFile is { } file) cover = await CoverImages.LoadThumbnailAsync(file); }
        catch (Exception error) when (IsExpected(error) || error is NotSupportedException or OperationCanceledException or System.Runtime.InteropServices.COMException) { }
        if (ReferenceEquals(continueGame, game)) ContinueCover.Source = cover;
    }

    private async Task RefreshContinueSavesAsync()
    {
        if (continueGame is not { } game) return;
        var revision = ++continueSavesRevision;
        try
        {
            var result = await backups.ReadAsync(game.Id);
            if (revision == continueSavesRevision) ShowContinueSaves(result);
        }
        catch (Exception error) when (IsExpected(error)) { if (revision == continueSavesRevision) { ContinueSaves.Text = ""; ContinueSavesDot.Visibility = Visibility.Collapsed; } }
    }

    private void ShowContinueSaves(BackupResult result)
    {
        if (continueGame?.Id != result.GameId) return;
        continueSavesRevision++;
        var (text, attention) = SaveSummary.For(result, DateTimeOffset.Now);
        ContinueSaves.Text = text;
        ContinueSaves.ToolTip = attention ? result.Message : null;
        ContinueSavesDot.Visibility = Visibility.Visible;
        ContinueSavesDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, attention ? "AppWarning" : result.LastSuccess is null ? "AppMuted" : "AppAccent");
    }

    /// <summary>Play, or Stop while that game runs. Also called every second with the running-game pill, so it does nothing when nothing changed.</summary>
    private void UpdateContinuePlay()
    {
        if (ContinueItem is not { } item || ContinueRow.Visibility != Visibility.Visible) return;
        var id = item.Game.Id;
        var phase = launches.GetState(id).Phase;
        var text = stoppingGames.Contains(id) ? "Stopping…" : phase switch { LaunchPhase.Starting => "Starting…", LaunchPhase.Running => "Stop", _ => "Play" };
        if (!Equals(ContinuePlayButton.Content, text)) { ContinuePlayButton.Content = text; AutomationProperties.SetName(ContinuePlayButton, text); }
        var usable = !editorOpen && !stoppingObservation && !quitPreparing && !stoppingGames.Contains(id);
        ContinuePlayButton.IsEnabled = usable && (phase == LaunchPhase.Running || !busy && phase != LaunchPhase.Starting && item.Game is { ExecutableMissing: false, IsReadOnly: false });
        // A greyed Play button needs its reason beside it.
        var when = phase == LaunchPhase.Running ? "Playing now" : item.Game.ExecutableMissing ? "Game not found · edit its location" : item.LastPlayedText;
        if (ContinueWhen.Text != when) ContinueWhen.Text = when;
    }

    private async void ContinuePlayClicked(object sender, RoutedEventArgs e)
    {
        if (ContinueItem is not { } item) return;
        if (IsRunning(item.Game.Id)) { await StopGameAsync(item.Game.Id); return; }
        // Play starts the selected game, so a game hidden by a tab or filter is shown first.
        if (GameList.ItemsSource is not IEnumerable<LibraryItemView> listed || !listed.Contains(item)) ShowUnfiltered(item);
        GameList.SelectedItem = item;
        if (ReferenceEquals(GameList.SelectedItem, item)) await PlayWithAsync(null);
    }

    private async void ContinueOpenClicked(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item) await NavigateToAsync(NavRoute.Game(item.Game.Id, "Overview"));
    }

    /// <summary>Clears every filter that could hide the game, and selects it.</summary>
    private void ShowUnfiltered(LibraryItemView item)
    {
        initializing = true;
        try
        {
            Search.Text = ""; StatusFilter.SelectedIndex = 0; ratingFilter = RatingFilters.Any; selectedTags.Clear();
            RemovedFilter.IsChecked = item.Game.Profile?.IsArchived == true;
        }
        finally { initializing = false; }
        ApplyFilters(item.Game.Id);
    }

    // ---------- the last seven days ----------
    private async Task RefreshWeekAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var key = new WeekKey(today, items.Sum(i => i.Game.PlayedSeconds ?? 0), items.Max(i => i.LastPlayedAt));
        if (key == weekKey) return;
        weekKey = key;
        // Only games played lately can have time in these days; two more days cover a session that ran past midnight.
        var since = DateTimeOffset.Now.AddDays(-9);
        var recent = items.Where(i => i.LastPlayedAt >= since).Select(i => i.Game.Id).ToArray();
        GamePlay[] played;
        try { played = await Task.Run(() => new StatisticsService(store, SteamHoursLinks).LoadDaysAsync(recent, TimeZoneInfo.Local)); }
        catch (Exception error) when (IsExpected(error)) { if (weekKey == key) weekKey = null; return; }
        if (weekKey != key) return;
        ShowWeek(PlayStatistics.Chart(played, ActivityGrouping.Day, today, DayOfWeek.Monday, 7));
    }

    private void ShowWeek(ChartBar[] days)
    {
        var total = days.Sum(d => d.Seconds);
        var text = total == 0 ? "Nothing played" : StatisticsView.Duration(total);
        WeekTotal.Text = text;
        AutomationProperties.SetName(WeekButton, $"Last 7 days: {text}. Open statistics");
        var culture = CultureInfo.CurrentCulture;
        StatisticsView.Bars(WeekChart, 224, 52, [.. days.Select(d => (culture.DateTimeFormat.GetAbbreviatedDayName(d.Start.DayOfWeek), d.Start.ToString("dddd d MMMM", culture), d.Seconds))]);
    }

    /// <summary>In a small window the banner gives its room to the games.</summary>
    private void LibrarySizeChanged(object sender, SizeChangedEventArgs e)
    {
        LibraryGeemo.Visibility = LibraryPanel.ActualWidth >= 1150 ? Visibility.Visible : Visibility.Collapsed;
        var low = LibraryPanel.ActualHeight < 620;
        ContinueCoverFrame.Width = low ? 48 : 88;
        ContinueCoverFrame.Height = low ? 72 : 132;
        ContinueLabel.Visibility = low ? Visibility.Collapsed : Visibility.Visible;
        ContinueSavesLine.Visibility = low ? Visibility.Collapsed : Visibility.Visible;
        WeekButton.Visibility = low || LibraryPanel.ActualWidth < 780 ? Visibility.Collapsed : Visibility.Visible;
    }
}
