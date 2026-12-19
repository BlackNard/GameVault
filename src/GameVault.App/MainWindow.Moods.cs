using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using GameVault.Core;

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
        var blink = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
        blink.Tick += (_, _) => { blink.Interval = TimeSpan.FromSeconds(4 + Random.Shared.Next(5)); Blink(); };
        blink.Start();
        Closed += (_, _) => blink.Stop();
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
        ShowFace(GeemoArt.Key(mood));
        if (changed) { Motion.Play(RailGeemo, MotionKind.Fade); }
    }

    private void ShowFace(string key)
    {
        RailGeemo.SetResourceReference(Image.SourceProperty, key);
        LibraryGeemo.Face(key);
        GameGeemo.Face(key);
    }

    /// <summary>The one thing that moves while nothing happens. Not while a game runs, in the background, or with Reduce motion.</summary>
    private async void Blink()
    {
        if (shownMood is not { } mood || !GeemoMoods.Blinks(mood) || !Motion.Enabled || !IsActive || launches.GetActiveStates().Length > 0) return;
        ShowFace(GeemoArt.BlinkKey(mood));
        await Task.Delay(140);
        if (shownMood == mood) ShowFace(GeemoArt.Key(mood));
    }

    /// <summary>A short hop when something went well.</summary>
    private void HopForSuccess()
    {
        if (launches.GetActiveStates().Length > 0) return;
        Motion.Hop(RailGeemo);
        Motion.Hop(LibraryGeemo);
    }

    private void MoodForBackup(BackupResult result)
    {
        if (result.Phase == BackupPhase.Working) backingUp.Add(result.GameId); else backingUp.Remove(result.GameId);
        if (result.Phase is BackupPhase.Failed or BackupPhase.Blocked) problemUntil = DateTimeOffset.UtcNow + ProblemLasts;
        else if (result.Phase == BackupPhase.Complete) HopForSuccess();
        UpdateNowPlaying();
    }
}
