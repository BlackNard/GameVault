using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml.Linq;

namespace GameVault.App.Tests;

/// <summary>The slim side bar (issue #123), loaded from the real markup without a window.</summary>
public sealed class RailTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly string[] Places = ["LibraryNav", "StatisticsNav", "JournalNav", "ListsNav", "BackupsNav", "CapturesNav"];

    private static XElement RailMarkup([CallerFilePath] string here = "") =>
        XDocument.Load(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App", "MainWindow.xaml")).Descendants().Single(e => (string?)e.Attribute(X + "Name") == "RailFrame");

    private static Border Load(bool wide, string theme = "Retro night")
    {
        var markup = new XElement(RailMarkup());
        markup.DescendantsAndSelf().Attributes().Where(a => a.Name.LocalName is "Click").Remove();
        // Local types need their assembly when the markup is read outside the app.
        var xaml = markup.ToString().Replace("clr-namespace:GameVault.App\"", "clr-namespace:GameVault.App;assembly=GameVault\"");
        var styles = (ResourceDictionary)Application.LoadComponent(new Uri("/GameVault;component/Styles.xaml", UriKind.Relative));
        foreach (var key in new[] { "RailButton", "RailIcon", "RailLabel" }) xaml = xaml.Replace("{StaticResource " + key + "}", "{DynamicResource " + key + "}");
        var rail = (Border)XamlReader.Parse(xaml);
        rail.Resources.MergedDictionaries.Add(styles);
        ThemePalette.Apply(rail, theme);
        Rail.SetWide(rail, wide);
        rail.Width = wide ? Rail.WideWidth : Rail.SlimWidth;
        rail.Measure(new Size(rail.Width, 800)); rail.Arrange(new Rect(0, 0, rail.Width, 800)); rail.UpdateLayout();
        return rail;
    }

    private static TextBlock Label(Border rail, string button) => ((Panel)((Button)rail.FindName(button)).Content).Children.OfType<TextBlock>().Single();

    [Fact]
    public void NamesShowOnlyWhenTheBarIsWide() => OnSta(() =>
    {
        var slim = Load(false);
        var wide = Load(true);
        foreach (var place in Places.Append("SettingsNav").Append("QuitButton"))
        {
            Assert.Equal(Visibility.Collapsed, Label(slim, place).Visibility);
            Assert.Equal(Visibility.Visible, Label(wide, place).Visibility);
            Assert.InRange(((Button)slim.FindName(place)).ActualWidth, 44, 52);                // a comfortable square to hit
            Assert.True(((Button)slim.FindName(place)).ActualHeight >= 44);
        }
    });

    [Fact]
    public void TheSelectedPlaceIsFilledEvenUnderThePointerStyle() => OnSta(() =>
    {
        var rail = Load(false);
        var button = (Button)rail.FindName("StatisticsNav");
        Rail.SetSelected(button, true);
        rail.UpdateLayout();
        Assert.Equal(((SolidColorBrush)rail.Resources["AppPrimaryText"]).Color, ((SolidColorBrush)button.Foreground).Color);
        var frame = (Border)button.Template.FindName("Frame", button);
        Assert.Equal(((SolidColorBrush)rail.Resources["AppPrimary"]).Color, ((SolidColorBrush)frame.Background).Color);
    });

    [Fact]
    public void EveryIconSaysItsNameOnHoverAndThePlacesKeepTheirOrder()
    {
        var buttons = RailMarkup().Descendants().Where(e => e.Name.LocalName == "Button" && e.Attribute(X + "Name") is not null).ToArray();
        foreach (var button in buttons.Where(b => (string)b.Attribute(X + "Name")! != "RailToggle"))
        {
            var name = (string)button.Attributes().Single(a => a.Name.LocalName == "AutomationProperties.Name");
            Assert.StartsWith(name, (string?)button.Attributes().SingleOrDefault(a => a.Name.LocalName == "SettingHelp.Text") ?? "", StringComparison.Ordinal);
        }
        Assert.Equal(Places, buttons.Select(b => (string)b.Attribute(X + "Name")!).Where(Places.Contains));
    }

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { failure = e; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
