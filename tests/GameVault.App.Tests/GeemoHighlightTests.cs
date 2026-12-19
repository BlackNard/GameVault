using System.IO;
using System.Runtime.CompilerServices;

namespace GameVault.App.Tests;

public sealed class GeemoHighlightTests
{
    private static string Read(string file, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App", file)));

    [Fact]
    public void TheKeyboardRingIsSolidAndFollowsTheTheme()
    {
        var styles = Read("Styles.xaml");
        var start = styles.IndexOf("x:Key=\"KeyboardFocus\"", StringComparison.Ordinal);
        var ring = styles[start..styles.IndexOf("</Style>", start, StringComparison.Ordinal)];
        Assert.DoesNotContain("StrokeDashArray", ring);
        Assert.Contains("AppRadius", ring);
        Assert.Contains("AppAccent", ring);
    }

    [Fact]
    public void ASettingLightsUpItsWholeRowAndClickingLeavesNoOutline()
    {
        var window = Read("MainWindow.xaml");
        var start = window.IndexOf("x:Key=\"SettingRow\"", StringComparison.Ordinal);
        Assert.Contains("IsMouseOver", window[start..window.IndexOf("</Style>", start, StringComparison.Ordinal)]);
        Assert.DoesNotContain("TargetName=\"Focus\" Property=\"BorderBrush\"", window);
    }
}
