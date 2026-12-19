using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class GeemoColourTests
{
    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    private static double Luminance(Color c)
    {
        static double Part(byte v) { var s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Part(c.R) + 0.7152 * Part(c.G) + 0.0722 * Part(c.B);
    }

    [Fact]
    public void RetroNightKeepsHisOwnColours() =>
        Assert.Equal(GeemoColours.Original, GeemoColours.For(ThemeCatalog.Find(ThemeCatalog.DefaultId)));

    [Fact]
    public void EveryOtherThemeDressesHimAndHisFaceStaysReadable()
    {
        foreach (var theme in ThemeCatalog.All.Where(t => t.Id != ThemeCatalog.DefaultId))
        {
            var colours = GeemoColours.For(theme);
            Assert.Equal((Color)ColorConverter.ConvertFromString(theme.Primary), colours.Body);
            var ratio = (Luminance(colours.Light) + 0.05) / (Luminance(colours.Screen) + 0.05);
            Assert.True(ratio >= 4.5, $"{theme.Id}: eyes on screen {ratio:0.0}:1");
        }
    }

    [Fact]
    public void ApplyingAThemeSwapsEveryPictureOfHim() => Sta(() =>
    {
        var element = new Grid();
        ThemePalette.ApplyDefinition(element, ThemeCatalog.Find("Arcade"));
        var arcade = Enum.GetValues<GeemoMood>().Select(m => element.Resources[GeemoArt.Key(m)]).ToList();
        Assert.All(arcade, Assert.NotNull);
        ThemePalette.ApplyDefinition(element, ThemeCatalog.Find("Vice City"));
        Assert.All(Enum.GetValues<GeemoMood>(), m => Assert.NotSame(arcade[(int)m], element.Resources[GeemoArt.Key(m)]));
    });
}
