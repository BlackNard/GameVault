using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;

namespace GameVault.App.Tests;

/// <summary>A maximized window with its own title bar spills over the screen edge by the resize border, hiding what sits at the bottom (the tour's "Skip the tour" button).</summary>
public sealed class MaximizedWindowTests
{
    private static string Source(string file, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App", file));

    [Fact]
    public void MaximizedContentIsPulledBackInsideTheScreen()
    {
        var border = new Thickness(8);
        Assert.Equal(border, WindowChromeBehavior.MaximizedInset(WindowState.Maximized, border));
        Assert.Equal(new Thickness(0), WindowChromeBehavior.MaximizedInset(WindowState.Normal, border));
        Assert.Equal(new Thickness(0), WindowChromeBehavior.MaximizedInset(WindowState.Minimized, border));
    }

    [Fact]
    public void TheMainWindowAppliesTheInsetWhenItsStateChanges()
    {
        Assert.Contains("x:Name=\"WindowRoot\"", Source("MainWindow.xaml"));
        var tray = Source("MainWindow.Tray.cs");
        Assert.Contains("WindowChromeBehavior.MaximizedInset", tray);
        Assert.Contains("WindowRoot.Margin", tray);
        Assert.Contains("Loaded +=", Source("MainWindow.xaml.cs"));
    }
}
