using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;

namespace GameVault.App;

// The game page's three facts, its recent sessions and the items of its "…" menu that need code (issue #127).
public partial class MainWindow
{
    private int recentRequest;

    private void ShowSavesFact(BackupResult result)
    {
        var (text, attention) = SaveSummary.For(result, DateTimeOffset.Now);
        SavesFact.Text = text.StartsWith("Saves ", StringComparison.Ordinal) ? char.ToUpperInvariant(text[6]) + text[7..] : text;
        SavesFact.SetResourceReference(TextBlock.ForegroundProperty, attention ? "AppWarning" : "AppText");
        SavesFactCard.ToolTip = attention ? result.Message : "Open Saves";
    }

    private async Task RefreshRecentSessionsAsync(LibraryItemView? item)
    {
        var request = ++recentRequest;
        if (item?.Game.Profile is null) { RecentSessions.Visibility = Visibility.Collapsed; return; }
        try
        {
            var history = await store.LoadHistoryAsync(item.Game.Id, includeJournals: false);
            var sessions = PlayStatistics.FromHistory(item.Name, false, history, TimeZoneInfo.Local, 0).Spans ?? [];
            if (request != recentRequest) return;
            RecentSessionRows.Children.Clear();
            foreach (var session in sessions.OrderByDescending(s => s.Start).Take(4))
            {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var length = new TextBlock { Text = StatisticsView.Duration(session.Seconds), FontWeight = FontWeights.SemiBold, Margin = new Thickness(12, 0, 0, 0) };
                DockPanel.SetDock(length, Dock.Right);
                row.Children.Add(length);
                row.Children.Add(Muted(session.Start.ToString("d MMM, HH:mm", System.Globalization.CultureInfo.CurrentCulture)));
                RecentSessionRows.Children.Add(row);
            }
            RecentSessions.Visibility = RecentSessionRows.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception error) when (IsExpected(error) || error is IOException) { if (request == recentRequest) RecentSessions.Visibility = Visibility.Collapsed; }
    }

    /// <summary>The recent list sits beside the description only when the page is wide enough for both.</summary>
    private void OverviewSizeChanged(object sender, SizeChangedEventArgs e) =>
        RecentColumn.Width = DetailFields.ActualWidth >= 820 ? new GridLength(272) : new GridLength(0);

    private void TimeFactClicked(object sender, RoutedEventArgs e)
    {
        GameTabClicked(OverviewTab, e);
        if (GameStatsSection.Visibility != Visibility.Visible) return;
        GameStatsSection.IsExpanded = true;
        GameStatsSection.BringIntoView();
    }

    private void CloseGameOptions(object sender, RoutedEventArgs e) => GameOptionsPopup.IsOpen = false;

    private void AddToListClicked(object sender, RoutedEventArgs e)
    {
        if (GameList.SelectedItem is not LibraryItemView item) return;
        var menu = new ContextMenu { PlacementTarget = GameOptionsButton, Placement = PlacementMode.Bottom, StaysOpen = false };
        var entry = new MenuItem();
        FillListMenu(new MenuItem(), entry, item);
        foreach (var list in entry.Items.OfType<MenuItem>().ToArray()) { entry.Items.Remove(list); menu.Items.Add(list); }
        menu.IsOpen = true;
    }
}
