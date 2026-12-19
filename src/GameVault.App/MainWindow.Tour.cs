using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.App;

// Geemo introduces himself (issue #141): once on the first start, and again from Settings.
public partial class MainWindow
{
    private TourView? tour;
    private TourStop[] tourStops = [];
    private int tourStep;
    /// <summary>He still has to introduce himself in this run, so nothing else opens over the start.</summary>
    private bool tourDue;

    private async void ShowTourOnFirstStart(object sender, RoutedEventArgs e)
    {
        Loaded -= ShowTourOnFirstStart;
        while (!stoppingObservation && tourDue && (!IsVisible || !libraryLoaded || !CanStartTour())) await Task.Delay(500);
        if (!stoppingObservation && tourDue) StartTour();
    }

    private bool CanStartTour() => tour is null && !(busy || editorOpen || quitPreparing || stoppingObservation || InlinePrompts.IsOpen(this));

    private void ReplayTourClicked(object sender, RoutedEventArgs e) { if (CanStartTour()) StartTour(); }

    private void StartTour()
    {
        tourDue = false;
        TourSeen.Write(paths);
        tourStops = GeemoTour.Script(usedBefore);
        tourStep = 0;
        tour = new TourView();
        Grid.SetColumnSpan(tour, 2);
        Panel.SetZIndex(tour, 1000);
        tour.Replied += TourReplied;
        tour.Skipped += EndTour;
        ContentRoot.Children.Add(tour);
        PaletteButton.IsEnabled = false;
        PreviewKeyDown += HoldKeysForTour;
        tour.UpdateLayout();
        ShowTourStop();
    }

    // The app's own shortcuts wait until he is done; moving between and pressing his buttons still works.
    private void HoldKeysForTour(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
        if (key is System.Windows.Input.Key.Tab or System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space or System.Windows.Input.Key.Escape
            or System.Windows.Input.Key.Left or System.Windows.Input.Key.Right or System.Windows.Input.Key.F4) return;
        e.Handled = true;
    }

    private async void ShowTourStop()
    {
        if (tour is not { } view) return;
        var stop = tourStops[tourStep];
        var button = stop.Place switch
        {
            TourPlace.Library => LibraryNav,
            TourPlace.Backups => BackupsNav,
            TourPlace.Journal => JournalNav,
            TourPlace.Settings => SettingsNav,
            _ => null,
        };
        // Pressing the side bar button opens the page the same way the player would.
        button?.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await Task.Delay(60);   // let the page lay out before lighting its button
        if (tour != view || stop != tourStops[tourStep]) return;
        UpdateLayout();
        view.Show(stop, button is null ? null : button.TransformToVisual(view).TransformBounds(new Rect(button.RenderSize)));
    }

    private async void TourReplied(TourReply reply)
    {
        if (tour is null) return;
        switch (reply.Action)
        {
            case TourAction.Next: tourStep = Math.Min(tourStep + 1, tourStops.Length - 1); ShowTourStop(); return;
            case TourAction.Finish: EndTour(); return;
            case TourAction.AddGame: EndTour(); AddGame(this, new RoutedEventArgs()); return;
            case TourAction.Theme:
                if (settingsReadOnly || await ApplyThemeAsync(reply.Value!) is { } problem) { tour?.Say("That one won't go on right now."); return; }
                ThemeName.Text = ThemeCatalog.Find(settings.Theme).Name;
                break;
            case TourAction.SoundsOn or TourAction.SoundsOff:
                SoundsChoice.IsChecked = reply.Action == TourAction.SoundsOn;
                SoundChoiceChanged(this, new RoutedEventArgs());
                break;
            case TourAction.Calm: GeemoMovementChoice.SelectedIndex = (int)GeemoMovement.Calm; break;
            case TourAction.Lively: GeemoMovementChoice.SelectedIndex = (int)GeemoMovement.Lively; break;
        }
        tour?.Say(reply.Answer!);
        tour?.Cheer();
    }

    private void EndTour()
    {
        if (tour is not { } view) return;
        tour = null;
        PreviewKeyDown -= HoldKeysForTour;
        PaletteButton.IsEnabled = true;
        ContentRoot.Children.Remove(view);
        LibraryNav.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        GeemoLife.Refresh();
        HopForSuccess();
    }
}
