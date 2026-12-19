using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using GameVault.Core;

namespace GameVault.App;

// Geemo's tips about settings (issue #133): at most one per start, each only once, never in the way of anything.
public partial class MainWindow
{
    private const int ClicksBeforeTip = 5;
    private TipsDocument tips = TipsDocument.Empty;
    private bool tipsWritable, tipShownThisStart;
    private int clicks;
    private GeemoTip? openTip;

    private async void InitializeTips()
    {
        try
        {
            var stored = await store.LoadTipsAsync();
            tipsWritable = !stored.IsReadOnly;
            tips = stored.Value ?? TipsDocument.Empty;
        }
        catch (Exception error) when (IsExpected(error)) { return; }   // without knowing what was seen, say nothing
        ShowTipsChoice();
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(CountClickForTip), true);
        var later = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(25) };
        later.Tick += (_, _) => { if (tipShownThisStart) later.Stop(); else OfferTip(false); };   // tries again while something is in the way
        later.Start();
        Closed += (_, _) => later.Stop();
    }

    private void CountClickForTip(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RepeatButton || ++clicks < ClicksBeforeTip) return;
        // After the click has done its work, so a dialog it opened is seen.
        _ = Dispatcher.InvokeAsync(() => OfferTip(true), DispatcherPriority.Background);
    }

    private bool TipWouldBeInTheWay() => tourDue || tour is not null || !IsLoaded || !IsActive || busy || editorOpen || quitPreparing || stoppingObservation
        || InlinePrompts.IsOpen(this) || launches.GetActiveStates().Length > 0 || toastQueue.Items.Any(t => t.IsError);

    private async void OfferTip(bool afterClicks)
    {
        if (tipShownThisStart || !tipsWritable || tips.Off || TipWouldBeInTheWay()) return;
        var sounds = SoundPlayback.App.Settings;
        var context = new TipContext(sounds.On, sounds.Clicks, ThemeCatalog.Find(settings.Theme).Font == ThemeFonts.Pixel);
        if (GeemoTips.Next(tips.Seen, context, afterClicks) is not { } tip) return;
        tipShownThisStart = true;
        openTip = tip;
        TipNote.Visibility = tips.Seen.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        TipScreen.Lines = 3;
        TipCard.Margin = new Thickness(RailFrame.ActualWidth + 16, 0, 0, 20);
        TipCard.Visibility = Visibility.Visible;
        TipScreen.Say(tip.Line);
        await SaveTipsAsync(tips with { Seen = [.. tips.Seen, tip.Id] });
    }

    private void HideTip() => TipCard.Visibility = Visibility.Collapsed;

    private void DismissTip(object sender, RoutedEventArgs e) => HideTip();

    private async void ShowTipSetting(object sender, RoutedEventArgs e)
    {
        HideTip();
        var entry = SettingsCatalog.Entries.FirstOrDefault(x => x.Target == openTip?.Setting);
        if (entry is not null && await NavigateToAsync(new NavRoute(NavKind.Settings, Section: entry.Category))) OpenSettingsEntry(entry);
    }

    private async Task SaveTipsAsync(TipsDocument changed)
    {
        tips = changed;
        if (!tipsWritable) return;
        try { await store.SaveTipsAsync(changed); }
        catch (Exception error) when (IsExpected(error)) { tipsWritable = false; }
    }

    private void ShowTipsChoice()
    {
        var was = initializing; initializing = true;
        GeemoTipsChoice.IsChecked = !tips.Off;
        GeemoTipsChoice.IsEnabled = tipsWritable;
        initializing = was;
    }

    private async void TipsChoiceChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        var off = GeemoTipsChoice.IsChecked != true;
        if (off) HideTip();
        await SaveTipsAsync(tips with { Off = off });
    }
}
