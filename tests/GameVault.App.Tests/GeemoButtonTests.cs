using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class GeemoButtonTests
{
    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    private static Button Built(string theme, Brush? background = null)
    {
        var button = new Button { Content = "Play" };
        button.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(new Uri("/GameVault;component/Styles.xaml", UriKind.Relative)));
        ThemePalette.Apply(button, theme);
        button.Style = (Style)button.Resources[typeof(Button)];
        if (background is not null) button.Background = background;
        button.Measure(new Size(200, 60)); button.Arrange(new Rect(0, 0, 200, 60)); button.UpdateLayout();
        return button;
    }

    private static Border Part(Button button, string name) => (Border)button.Template.FindName(name, button);

    [Fact]
    public void RetroNightHasSmallCorners() => Sta(() =>
    {
        var button = Built("Retro night");
        Assert.Equal(new CornerRadius(6), button.FindResource("AppRadius"));
        Assert.Equal(new CornerRadius(4), button.FindResource("AppRadiusTiny"));
    });

    [Fact]
    public void EveryThemeGivesButtonsADarkerShadow() => Sta(() =>
    {
        foreach (var theme in ThemeCatalog.All)
        {
            var shadow = ((SolidColorBrush)Part(Built(theme.Id), "Shadow").Background).Color;
            var chrome = (Color)ColorConverter.ConvertFromString(theme.Chrome);
            Assert.True(shadow.R <= chrome.R && shadow.G <= chrome.G && shadow.B <= chrome.B, theme.Id);
        }
    });

    [Fact]
    public void APressedButtonMovesDownOntoItsShadow() => Sta(() =>
    {
        var button = Built("Retro night");
        var pressed = button.Template.Triggers.OfType<Trigger>().Single(t => t.Property == System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty);
        var move = pressed.Setters.OfType<Setter>().Single(s => s.TargetName == "Frame" && s.Property == UIElement.RenderTransformProperty);
        Assert.Equal(3, ((TranslateTransform)move.Value).Y);
        Assert.Equal(new Thickness(0, 3, 0, -3), Part(button, "Shadow").Margin);
    });

    [Fact]
    public void ASeeThroughButtonHasNoShadow() => Sta(() =>
        Assert.Equal(Visibility.Hidden, Part(Built("Retro night", Brushes.Transparent), "Shadow").Visibility));
}
