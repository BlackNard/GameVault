using System.Windows;
using System.Windows.Automation;
using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.App;

// The side bar (issue #123): Geemo, the places to go, the games opened last, and a button that shows or hides the names.
public partial class MainWindow
{
    private GeemoMood? railMood;

    private void InitializeRail()
    {
        ApplyRailWidth(RailPreference.IsWide(paths));
        ShowRailMood(false);
    }

    private void ApplyRailWidth(bool wide)
    {
        Rail.SetWide(RailFrame, wide);
        RailFrame.Width = wide ? Rail.WideWidth : Rail.SlimWidth;
        SettingHelp.SetText(RailToggle, wide ? "Hide names: shows icons only." : "Show names beside the icons.");
        AutomationProperties.SetName(RailToggle, wide ? "Hide names" : "Show names");
        RailToggleText.Text = "Hide names";
        RailToggleIcon.LayoutTransform = new System.Windows.Media.ScaleTransform(wide ? -1.25 : 1.25, 1.25);
    }

    private void RailToggleClicked(object sender, RoutedEventArgs e)
    {
        var wide = !Rail.GetWide(RailFrame);
        ApplyRailWidth(wide);
        try { RailPreference.Set(paths, wide); }
        catch (Exception error) when (IsExpected(error)) { OperationNotice.Text = "The side bar's width could not be saved. " + error.Message; }
    }

    /// <summary>Geemo plays along while a game runs. The other moods come with their own stage.</summary>
    private void ShowRailMood(bool playing)
    {
        var mood = playing ? GeemoMood.Playing : GeemoMood.Idle;
        if (mood == railMood) return;
        railMood = mood;
        RailGeemo.SetResourceReference(System.Windows.Controls.Image.SourceProperty, GeemoArt.Key(mood));
    }
}
