using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.App;

// Geemo's mood and movement (issue #135): what he looks like, when he hops and blinks, and the small pop of tabs and menus.
public partial class MainWindow
{
    private static bool popsHooked;
    private static readonly TimeSpan GreetingLasts = TimeSpan.FromSeconds(8), ProblemLasts = TimeSpan.FromSeconds(30);
    private readonly HashSet<Guid> backingUp = [];
    private readonly DateTimeOffset openedAt = DateTimeOffset.UtcNow;
    private DateTimeOffset problemUntil;
    private bool recapOpen;
    private GeemoMood? shownMood;

    private void InitializeMoods()
    {
        if (!popsHooked)
        {
            popsHooked = true;
            EventManager.RegisterClassHandler(typeof(RadioButton), ButtonBase.ClickEvent, new RoutedEventHandler((s, _) => Motion.Pop((FrameworkElement)s)));
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler((s, _) => Motion.Pop((FrameworkElement)s)));
            EventManager.RegisterClassHandler(typeof(TabItem), Selector.SelectedEvent, new RoutedEventHandler((s, e) => { if (ReferenceEquals(s, e.OriginalSource) && ((TabItem)s).IsLoaded) Motion.Pop((FrameworkElement)s); }));
        }
        GeemoLife.Chosen = MovementPreference.Load(paths);
        LibraryGeemo.Rank = GameGeemo.Rank = GeemoStage.PageHeader;
        TipScreen.Rank = GeemoStage.Tip;
        Activated += (_, _) => GeemoLife.Refresh();
        Deactivated += (_, _) => GeemoLife.Refresh();
        var was = initializing; initializing = true;
        GeemoMovementChoice.SelectedIndex = (int)GeemoLife.Chosen;
        initializing = was;
    }

    private void MovementChoiceChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (initializing) return;
        var chosen = (GeemoMovement)Math.Max(0, GeemoMovementChoice.SelectedIndex);
        try { MovementPreference.Save(paths, chosen); GeemoLife.Chosen = chosen; GeemoLife.Refresh(); }
        catch (Exception error) when (IsExpected(error) || error is System.IO.IOException) { ShowToast("Could not save the setting", error.Message, true); }
    }

    /// <summary>Called each second and when something happens; the picture only changes when the mood does.</summary>
    private void UpdateMood(bool running)
    {
        var now = DateTimeOffset.UtcNow;
        var last = items.Max(i => i.LastPlayedAt);
        var mood = GeemoMoods.For(new MoodContext(recapOpen, running, now < problemUntil, backingUp.Count > 0, now - openedAt < GreetingLasts,
            greeting == 3, last is { } at ? now - at : null));
        if (mood == shownMood) return;
        var changed = shownMood is not null;
        shownMood = mood;
        GeemoLife.SetMood(RailGeemo, mood);
        LibraryGeemo.Face(mood);
        GameGeemo.Face(mood);
        if (changed) Motion.Play(RailGeemo, MotionKind.Fade);
    }

    /// <summary>A short hop when something went well.</summary>
    private void HopForSuccess()
    {
        if (launches.GetActiveStates().Length > 0) return;
        GeemoLife.Hop(RailGeemo);
        if (LibraryGeemo.Picture is { } face) GeemoLife.Hop(face);
    }

    private void MoodForBackup(BackupResult result)
    {
        if (result.Phase == BackupPhase.Working) backingUp.Add(result.GameId); else backingUp.Remove(result.GameId);
        if (result.Phase is BackupPhase.Failed or BackupPhase.Blocked) problemUntil = DateTimeOffset.UtcNow + ProblemLasts;
        else if (result.Phase == BackupPhase.Complete) HopForSuccess();
        UpdateNowPlaying();
    }
}
