using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// The small startup window: Geemo, the name and a short status line, in the saved theme. It is shown before anything is read, never takes
/// focus, has no taskbar button and no animation when the player asked for reduced motion.
/// </summary>
public sealed class SplashWindow : Window
{
    private bool closed;
    private readonly GeemoScreen status = new(mascot: false) { Margin = new Thickness(0, 10, 0, 18), HorizontalAlignment = HorizontalAlignment.Center };

    public SplashWindow(string theme, bool reduceMotion)
    {
        Title = "GameVault";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Width = 460;
        Height = 360;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ThemePalette.Apply(this, theme);
        SetResourceReference(System.Windows.Documents.TextElement.FontFamilyProperty, "AppBodyFont");
        AutomationProperties.SetName(this, "GameVault is starting");

        var frame = new Border { BorderThickness = new Thickness(1), Margin = new Thickness(8) };
        frame.SetResourceReference(Border.CornerRadiusProperty, "AppRadiusLarge");
        frame.SetResourceReference(Border.BackgroundProperty, "AppBackground");
        frame.SetResourceReference(Border.BorderBrushProperty, "AppLine");
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var lift = new TranslateTransform();
        var geemo = new Image { Width = 132, Height = 132, HorizontalAlignment = HorizontalAlignment.Center, RenderTransform = lift };
        geemo.SetResourceReference(Image.SourceProperty, GeemoArt.Key(GeemoMood.Hello));
        stack.Children.Add(geemo);
        var moving = !reduceMotion && SystemParameters.ClientAreaAnimation;
        // Loading is not idle, so Geemo may hop while it lasts.
        if (moving) lift.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(0, -9, TimeSpan.FromMilliseconds(380)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.QuadraticEase() });
        status.Animate = () => moving;
        status.Say("Loading your library…");
        var name = new TextBlock { Text = "GameVault", FontSize = 28, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) }.AsTitle();
        name.SetResourceReference(TextBlock.ForegroundProperty, "AppText");
        stack.Children.Add(name);
        stack.Children.Add(status);
        var bar = new ProgressBar { Width = 160, Height = 3, IsIndeterminate = !reduceMotion, Value = reduceMotion ? 100 : 0, Maximum = 100, Focusable = false, BorderThickness = new Thickness(0) };
        bar.SetResourceReference(ForegroundProperty, "AppPrimary");
        bar.SetResourceReference(BackgroundProperty, "AppRaised");
        stack.Children.Add(bar);
        frame.Child = stack;
        Content = frame;
    }

    public bool IsClosed => closed;

    public void ShowStatus(string text) => status.Say(text);

    /// <summary>Closes the window once; calling it again (for example from a failure path) does nothing.</summary>
    public void CloseOnce()
    {
        if (closed) return;
        closed = true;
        try { Close(); }
        catch (InvalidOperationException) { }
    }

}
