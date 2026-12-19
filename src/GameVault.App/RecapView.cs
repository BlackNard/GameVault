using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using GameVault.Core;

namespace GameVault.App;

/// <summary>The year recap (issue #117): full-window slides the player pages through with the arrow keys or the buttons. Everything on it is drawn from
/// <see cref="RecapSlide"/>s, so the words live (and are tested) in <see cref="YearRecap"/>.</summary>
public sealed class RecapView : UserControl
{
    private const double ContentWidth = 760;
    private readonly RecapSlide[] slides;
    private readonly Func<Guid, string?> coverOf;
    private readonly Border stage = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MaxWidth = ContentWidth };
    private readonly Button back = new() { Content = "Back", MinWidth = 100 };
    private readonly Button next = new() { MinWidth = 100 };
    private readonly Button close = new() { Content = "Close", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly StackPanel dots = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private int index;

    public event EventHandler<bool>? Completed;

    public RecapView(string theme, IReadOnlyList<RecapSlide> slides, Func<Guid, string?> coverOf)
    {
        this.slides = [.. slides];
        this.coverOf = coverOf;
        SetResourceReference(BackgroundProperty, "AppBackground");
        SetResourceReference(ForegroundProperty, "AppText");
        FontSize = 16;
        SetResourceReference(System.Windows.Documents.TextElement.FontFamilyProperty, "AppBodyFont");
        Focusable = true;
        ThemePalette.Apply(this, theme);

        var root = new DockPanel { Margin = new Thickness(8, 0, 8, 0) };
        DockPanel.SetDock(close, Dock.Top);
        close.ToolTip = "Close the recap (Esc)";
        close.Margin = new Thickness(0, 0, 0, 8);
        var party = new Image { Width = 112, Height = 128, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 0), IsHitTestVisible = false };
        GeemoLife.SetRank(party, GeemoStage.Overlay);
        GeemoLife.SetMood(party, GeemoMood.Party);
        var head = new Grid();
        head.Children.Add(party);
        head.Children.Add(close);
        close.VerticalAlignment = VerticalAlignment.Top;
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);

        var bottom = new Grid { Margin = new Thickness(0, 12, 0, 4) };
        bottom.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        bottom.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        back.HorizontalAlignment = HorizontalAlignment.Left;
        next.HorizontalAlignment = HorizontalAlignment.Right;
        next.SetResourceReference(StyleProperty, "PrimaryButton");
        back.ToolTip = "The previous slide (Left arrow)";
        Grid.SetColumn(dots, 1);
        Grid.SetColumn(next, 2);
        bottom.Children.Add(back);
        bottom.Children.Add(dots);
        bottom.Children.Add(next);
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(bottom);
        root.Children.Add(new ScrollViewer { Content = stage, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(8) });
        Content = root;
        AutomationProperties.SetName(this, "Your year in games");

        for (var i = 0; i < this.slides.Length; i++)
        {
            var dot = new Ellipse { Width = 8, Height = 8, Margin = new Thickness(4, 0, 4, 0) };
            dots.Children.Add(dot);
        }
        back.Click += (_, _) => Go(index - 1);
        next.Click += (_, _) => { if (index >= this.slides.Length - 1) Completed?.Invoke(this, false); else Go(index + 1); };
        close.Click += (_, _) => Completed?.Invoke(this, false);
        PreviewKeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Escape: Completed?.Invoke(this, false); break;
                case Key.Right or Key.PageDown or Key.Space or Key.Enter when e.OriginalSource is not Button: next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); break;
                case Key.Left or Key.PageUp: Go(index - 1); break;
                case Key.Home: Go(0); break;
                case Key.End: Go(this.slides.Length - 1); break;
                default: return;
            }
            e.Handled = true;
        };
        Show();
        Loaded += (_, _) => Focus();
    }

    public Task<bool> CanLeaveAsync() => Task.FromResult(true);

    public int Index => index;
    public int Count => slides.Length;

    private void Go(int to)
    {
        to = Math.Clamp(to, 0, slides.Length - 1);
        if (to == index) return;
        index = to;
        Show();
        Motion.Play(stage, MotionKind.Page);
    }

    private void Show()
    {
        var slide = slides[index];
        stage.Child = Build(slide);
        back.IsEnabled = index > 0;
        next.Content = index >= slides.Length - 1 ? "Done" : "Next";
        next.ToolTip = index >= slides.Length - 1 ? "Close the recap" : "The next slide (Right arrow)";
        for (var i = 0; i < dots.Children.Count; i++)
            ((Ellipse)dots.Children[i]).SetResourceReference(Shape.FillProperty, i == index ? "AppAccent" : "AppLine");
        AutomationProperties.SetItemStatus(this, $"Slide {index + 1} of {slides.Length}: {slide.Heading}");
    }

    private FrameworkElement Build(RecapSlide slide)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = ContentWidth };
        var heading = new TextBlock { Text = slide.Heading, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "AppMuted");
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level1);
        panel.Children.Add(heading);
        if (slide.CoverGameId is { } game && Cover(game) is { } cover) panel.Children.Add(cover);
        if (slide.Big.Length > 0)
        {
            var big = new TextBlock
            {
                Text = slide.Big, FontSize = slide.Kind == RecapKind.Title ? 96 : 56, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10)
            };
            big.SetResourceReference(TextBlock.ForegroundProperty, "AppAccent");
            panel.Children.Add(big);
        }
        if (slide.Caption.Length > 0)
            panel.Children.Add(new TextBlock { Text = slide.Caption, FontSize = 20, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) });
        if (slide.Bars.Length > 0) panel.Children.Add(Bars(slide.Bars));
        return panel;
    }

    private FrameworkElement? Cover(Guid game)
    {
        var file = coverOf(game);
        if (file is null || !File.Exists(file)) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(file);
            image.DecodePixelWidth = 440;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            var frame = new Border { Width = 220, Height = 330, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 16),
                Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill } }.Rounded();
            AutomationProperties.SetName(frame, "Cover");
            return frame;
        }
        catch (Exception error) when (error is IOException or NotSupportedException or UnauthorizedAccessException or InvalidOperationException or ArgumentException) { return null; }
    }

    private static FrameworkElement Bars(RecapBar[] bars)
    {
        // A star column takes what is left, so the grid needs a width of its own inside the centred panel.
        var grid = new Grid { Margin = new Thickness(0, 14, 0, 0), Width = 640, HorizontalAlignment = HorizontalAlignment.Center };
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(190) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(110) });
        for (var row = 0; row < bars.Length; row++)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var bar = bars[row];
            var label = new TextBlock { Text = bar.Label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 12, 4), ToolTip = bar.Label };
            var track = new Grid { VerticalAlignment = VerticalAlignment.Center, Height = 14, Margin = new Thickness(0, 4, 0, 4) };
            var fraction = Math.Clamp(bar.Fraction, 0, 1);
            track.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(fraction, 0.0001), GridUnitType.Star) });
            track.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(1 - fraction, 0.0001), GridUnitType.Star) });
            var fill = new Border { CornerRadius = new CornerRadius(7), Visibility = fraction > 0 ? Visibility.Visible : Visibility.Hidden };
            fill.SetResourceReference(Border.BackgroundProperty, "AppAccent");
            track.Children.Add(fill);
            var value = new TextBlock { Text = bar.Value, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 4, 0, 4) };
            value.SetResourceReference(TextBlock.ForegroundProperty, "AppMuted");
            Grid.SetRow(label, row);
            Grid.SetRow(track, row);
            Grid.SetColumn(track, 1);
            Grid.SetRow(value, row);
            Grid.SetColumn(value, 2);
            grid.Children.Add(label);
            grid.Children.Add(track);
            grid.Children.Add(value);
        }
        return grid;
    }
}
