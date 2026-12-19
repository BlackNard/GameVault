using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.App;

// Geemo's sounds (issue #131): what plays when, and the three settings.
public partial class MainWindow
{
    private static bool pressSoundsHooked;
    private readonly HashSet<Guid> startSounded = [];

    private void InitializeSounds()
    {
        var sounds = SoundPlayback.App;
        sounds.Settings = SoundPreference.Load(paths);
        sounds.Output = SoundPlayback.Speaker();
        sounds.GameRunning = () => launches.GetActiveStates().Any(s => s.Phase == LaunchPhase.Running);
        sounds.Focused = () => IsActive;
        if (!pressSoundsHooked)
        {
            pressSoundsHooked = true;
            EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent, new RoutedEventHandler(PressSound), true);
            EventManager.RegisterClassHandler(typeof(MenuItem), MenuItem.ClickEvent, new RoutedEventHandler(PressSound), true);
        }
        ShowSoundChoices();
    }

    // The handler runs for every button and menu item on the event's way up; only the one pressed makes a sound.
    private static void PressSound(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OriginalSource)) return;
        if (SoundPlayback.PressOf(sender) is { } sound) SoundPlayback.App.Play(sound);
    }

    private void SoundForLaunch(Guid game, LaunchPhase phase)
    {
        if (phase is not (LaunchPhase.Starting or LaunchPhase.Running)) { startSounded.Remove(game); return; }
        if (startSounded.Add(game)) SoundPlayback.App.Play(GeemoSound.GameStart);
    }

    private static void SoundForBackup(BackupPhase phase)
    {
        if (phase == BackupPhase.Complete) SoundPlayback.App.Play(GeemoSound.SavesBackedUp);
        else if (phase is BackupPhase.Failed or BackupPhase.Blocked) SoundPlayback.App.Play(GeemoSound.Problem);
    }

    private void ShowSoundChoices()
    {
        var was = initializing; initializing = true;
        var settings = SoundPlayback.App.Settings;
        SoundsChoice.IsChecked = settings.On;
        ClickSoundsChoice.IsChecked = settings.Clicks;
        SoundVolumeChoice.SelectedIndex = settings.Volume <= 30 ? 0 : settings.Volume < 90 ? 1 : 2;
        initializing = was;
    }

    private void SoundChoiceChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        var chosen = new SoundSettings(SoundsChoice.IsChecked == true, ClickSoundsChoice.IsChecked == true,
            SoundVolumeChoice.SelectedIndex switch { 0 => 30, 2 => 100, _ => 60 });
        if (ReferenceEquals(sender, SoundVolumeChoice)) chosen = SoundRules.WithVolume(chosen, chosen.Volume);
        try
        {
            SoundPreference.Save(paths, chosen);
            SoundPlayback.App.Settings = chosen;
            ShowSoundChoices();
            SoundPlayback.App.Play(GeemoSound.Notice);   // hear the new setting
        }
        catch (Exception error) when (IsExpected(error) || error is System.IO.IOException)
        {
            ShowSoundChoices();
            ShowToast("Could not save the setting", error.Message, true);
        }
    }
}
