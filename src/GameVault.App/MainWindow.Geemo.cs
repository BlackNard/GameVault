using System.Windows;
using GameVault.Core;

namespace GameVault.App;

// Geemo's screens in the library and on the game page (issue #129).
public partial class MainWindow
{
    private readonly int greeting = Random.Shared.Next(4);
    private readonly GeemoVoice voice = new(Random.Shared.Next(1000));

    /// <summary>Called whenever the pages may have changed; a line already on a screen is not typed again.</summary>
    private void UpdateGeemo()
    {
        if (LibraryGeemo is null) return;
        var recent = ContinueItem;
        LibraryGeemo.Say(recent is not null && IsRunning(recent) ? GeemoLines.Game(recent.Name, true) : GeemoLines.Library(recent?.Name, greeting));
        if (GameList.SelectedItem is LibraryItemView item) GameGeemo.Say(GeemoLines.Game(item.Name, IsRunning(item), greeting + item.Name.Length));
    }

    // The screens give way to the search box and the title when there is not room for both.
    private void GameBannerSizeChanged(object sender, SizeChangedEventArgs e) =>
        GameGeemo.Visibility = e.NewSize.Width >= 1000 ? Visibility.Visible : Visibility.Collapsed;

    private bool IsRunning(LibraryItemView item) => item.Game.Profile is { } profile && launches.GetState(profile.Id).Phase == LaunchPhase.Running;
}
