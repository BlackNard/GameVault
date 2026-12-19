using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace GameVault.App.Tests;

public sealed class GeemoScreensTests
{
    private static string App([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App"));

    /// <summary>Cards built in code take their corners from the theme too. Thin bars and the theme preview keep their own.</summary>
    [Fact]
    public void NoViewBuildsACardWithItsOwnCorners()
    {
        var offenders = Directory.GetFiles(App(), "*.cs")
            .Where(f => Path.GetFileName(f) is not ("ThemePickerView.cs" or "ThemePalette.cs" or "RoundedBorder.cs"))
            .SelectMany(f => File.ReadAllLines(f).Where(l => Regex.IsMatch(l, @"new CornerRadius\((6|8|10|11|12|14|16)\)")).Select(_ => Path.GetFileName(f)))
            .ToList();
        Assert.Empty(offenders);
    }

    /// <summary>A title font put on an icon glyph shows an empty box.</summary>
    [Fact]
    public void IconsKeepTheirIconFont()
    {
        var offenders = Directory.GetFiles(App(), "*.cs")
            .SelectMany(f => File.ReadAllLines(f).Where(l => l.Contains("Fluent Icons") && l.Contains(".AsTitle()")).Select(_ => Path.GetFileName(f)))
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void GeemoGreetsOnTheWelcomeWhatsNewAndEmptyScreens()
    {
        foreach (var file in new[] { "WelcomeView.cs", "WhatsNewView.cs", "StatisticsView.cs", "ListsView.cs", "JournalView.cs", "MainWindow.xaml" })
            Assert.Contains("GeemoScreen", File.ReadAllText(Path.Combine(App(), file)));
    }
}
