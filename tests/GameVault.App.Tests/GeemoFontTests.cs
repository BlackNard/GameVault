using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class GeemoFontTests
{
    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    private static ResourceDictionary Styles() => (ResourceDictionary)Application.LoadComponent(new Uri("/GameVault;component/Styles.xaml", UriKind.Relative));

    [Theory]
    [InlineData("AppBodyFont", "Nunito", new[] { 400, 600, 700 })]
    [InlineData("AppPixelFont", "Pixelify Sans", new[] { 400, 600 })]
    public void FontsAreBundledWithTheirWeights(string key, string name, int[] weights) => Sta(() =>
    {
        var typefaces = ((FontFamily)Styles()[key]).GetTypefaces().ToList();
        foreach (var weight in weights)
        {
            var face = typefaces.Single(t => t.Weight.ToOpenTypeWeight() == weight && t.Style == FontStyles.Normal);
            Assert.True(face.TryGetGlyphTypeface(out var glyphs));
            Assert.Contains(name, string.Join(' ', glyphs.Win32FamilyNames.Values));
        }
    });

    [Fact]
    public void OnlyTheRetroThemesUsePixelLettersAndEveryFontExists() => Sta(() =>
    {
        Assert.Equal(["Retro night", "Arcade"], ThemeCatalog.All.Where(t => t.Font == ThemeFonts.Pixel).Select(t => t.Id));
        Assert.All(ThemeCatalog.All, theme => Assert.NotEmpty(AppFonts.Family(theme.Font).GetTypefaces()));
        var installed = Fonts.SystemFontFamilies.SelectMany(f => f.FamilyNames.Values).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.All(ThemeCatalog.All.Select(t => t.Font).Where(f => f is not (ThemeFonts.Pixel or ThemeFonts.Round or ThemeFonts.System or "Bahnschrift SemiCondensed" or "Sitka Text" or "Sitka Display")),
            font => Assert.Contains(font, installed));
    });

    [Theory]
    [InlineData(ThemeFonts.Pixel, "Pixelify")]
    [InlineData(ThemeFonts.Round, "Nunito")]
    [InlineData(ThemeFonts.Mono, "Space Mono")]
    public void TheBundledFontIsReallyUsedNotItsFallback(string font, string name) => Sta(() =>
    {
        Styles();
        var face = AppFonts.Family(font).GetTypefaces().First(t => t.Weight == FontWeights.Normal && t.Style == FontStyles.Normal);
        Assert.True(face.TryGetGlyphTypeface(out var glyphs));
        Assert.Contains(name, string.Join(' ', glyphs.Win32FamilyNames.Values));
    });

    [Fact]
    public void APlainPartGetsTheRoundFontAndTheRestKeepTheThemes() => Sta(() =>
    {
        var before = AppFonts.Plain;
        try
        {
            AppFonts.Plain = new HashSet<FontArea> { FontArea.Text };
            var resources = new ResourceDictionary();
            AppFonts.Apply(resources, ThemeCatalog.Find("Retro night"));
            Assert.Contains("Nunito", ((FontFamily)resources["AppBodyFont"]).Source);
            foreach (var key in new[] { "AppTitleFont", "AppGeemoFont" }) Assert.Contains("Pixelify", ((FontFamily)resources[key]).Source);
            Assert.Contains("Space Mono", ((FontFamily)resources["AppControlFont"]).Source);
        }
        finally { AppFonts.Plain = before; }
    });

    [Fact]
    public void EveryNamedButtonStyleSaysWhichFontItUses() => Sta(() =>
    {
        var styles = Styles();
        foreach (var key in new[] { "ChipRadio", "TabRadio", "ChipButton", "TabLink", "RailButton", "TitleIconButton", "TitlePillButton", "HeroIconButton" })
            Assert.Contains(((Style)styles[key]).Setters.OfType<Setter>(), s => s.Property == Control.FontFamilyProperty);
    });

    [Fact]
    public void NoViewNamesSegoeAsItsFont()
    {
        var app = Path.Combine(Root(), "src", "GameVault.App");
        var offenders = Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs") || f.EndsWith(".xaml")) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.EndsWith("PdfNoteWriter.cs") && !f.EndsWith("Styles.xaml") && !f.EndsWith("AppFonts.cs") && !f.EndsWith("ThemeFonts.cs"))
            .Where(f => File.ReadAllText(f).Contains("Segoe UI")).Select(Path.GetFileName).ToList();
        Assert.Empty(offenders);
        Assert.DoesNotContain("Setter Property=\"FontFamily\" Value=\"Segoe UI", File.ReadAllText(Path.Combine(app, "Styles.xaml")));
    }

    [Fact]
    public void FontLicencesShipWithTheApp()
    {
        var project = File.ReadAllText(Path.Combine(Root(), "src", "GameVault.App", "GameVault.App.csproj"));
        var notices = File.ReadAllText(Path.Combine(Root(), "THIRD-PARTY-NOTICES.txt"));
        foreach (var file in new[] { "OFL-Nunito.txt", "OFL-PixelifySans.txt", "OFL-SpaceMono.txt" }) Assert.Contains("licenses/fonts/" + file, project);
        Assert.Contains("Nunito", notices); Assert.Contains("Pixelify Sans", notices); Assert.Contains("SIL Open Font License", notices);
    }
}
