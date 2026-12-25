using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// Geemo's live tour (issue #141): the app dims, one place stays lit, and he hops beside it and talks. It only draws and reports
/// replies; <c>MainWindow.Tour</c> opens the pages and applies the choices.
/// </summary>
internal sealed class TourView : Canvas
{
    private const double Size = 150, BubbleWidth = 440, Edge = 24;

    private readonly Path dim = new() { Fill = new SolidColorBrush(Color.FromArgb(0xB4, 0x0C, 0x08, 0x14)) };
    private readonly Border light = new() { BorderThickness = new Thickness(2), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    // He is switched on and hops on this stand; GeemoLife keeps moving the picture inside it.
    private readonly Grid stand = new() { Width = Size, Height = Size, RenderTransformOrigin = new Point(0.5, 0.5) };
    private readonly Image geemo = new() { Width = Size, Height = Size };
    private readonly StackPanel talk = new() { Width = BubbleWidth };
    private readonly GeemoScreen screen = new(mascot: false) { Lines = 4 };
    private readonly WrapPanel replies = new() { Margin = new Thickness(0, 10, 0, 0) };
    private readonly Button skip = new() { Content = "Skip the tour" };
    private Rect? target;
    private bool placed;

    public event Action<TourReply>? Replied;
    public event Action? Skipped;

    /// <summary>Whether he hops; off with Reduce motion or when his movement is set to Still.</summary>
    internal Func<bool> Moving { get; set; } = () => Motion.Enabled && GeemoLife.Chosen != GeemoMovement.Still;

    public TourView()
    {
        Focusable = true;
        ClipToBounds = true;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.Cycle);
        AutomationProperties.SetName(this, "Geemo's tour");
        light.SetResourceReference(Border.BorderBrushProperty, "AppAccent");
        light.SetResourceReference(Border.CornerRadiusProperty, "AppRadius");
        GeemoLife.SetMood(geemo, GeemoMood.Hello);
        GeemoLife.SetRank(geemo, GeemoStage.Overlay);
        stand.Children.Add(geemo);
        talk.Children.Add(screen);
        talk.Children.Add(replies);
        skip.Click += (_, _) => Skipped?.Invoke();
        dim.MouseLeftButtonDown += (_, _) => screen.ShowAll();
        foreach (var child in new UIElement[] { dim, light, stand, talk, skip }) Children.Add(child);
        SizeChanged += (_, _) => Arrange(animate: false);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Skipped?.Invoke(); } };
    }

    internal IEnumerable<Button> Replies => replies.Children.OfType<Button>();
    internal Button SkipButton => skip;
    internal string Said => AutomationProperties.GetName(screen);

    public void Show(TourStop stop, Rect? lit)
    {
        target = lit;
        GeemoLife.SetMood(geemo, stop.Mood);
        replies.Children.Clear();
        foreach (var reply in stop.Replies)
        {
            var button = new Button { Content = reply.Text, Margin = new Thickness(0, 0, 8, 8), MinWidth = 90 };
            if (replies.Children.Count == 0) button.SetResourceReference(StyleProperty, "PrimaryButton");
            button.Click += (_, _) => Replied?.Invoke(reply);
            replies.Children.Add(button);
        }
        // While he offers looks, the page behind shows through so they can be seen.
        dim.Opacity = stop.Replies.Any(r => r.Action == TourAction.Theme) ? 0.4 : 1;
        Say(stop.Line);
        Arrange(animate: true);
        Dispatcher.BeginInvoke(() => Replies.FirstOrDefault()?.Focus(), System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>A new line where he stands, with a babble to go with it.</summary>
    public void Say(string line)
    {
        screen.Say(line);
        SoundPlayback.App.Play(GeemoSound.Talk);
    }

    public void Cheer() => GeemoLife.Hop(geemo);

    /// <summary>Puts the light on the target and him, his words and buttons beside it (or all in the middle).</summary>
    private void Arrange(bool animate)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var whole = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight));
        dim.Data = target is { } hole ? new CombinedGeometry(GeometryCombineMode.Exclude, whole, new RectangleGeometry(hole, 8, 8)) : whole;
        light.Visibility = target is null ? Visibility.Collapsed : Visibility.Visible;
        if (target is { } lit) { light.Width = lit.Width + 6; light.Height = lit.Height + 6; SetLeft(light, lit.X - 3); SetTop(light, lit.Y - 3); }

        talk.Measure(new Size(BubbleWidth, double.PositiveInfinity));
        var words = Math.Max(talk.DesiredSize.Height, 120);
        var (left, top, talkLeft, talkTop) = Place(target, new Size(ActualWidth, ActualHeight), words);
        SetLeft(talk, talkLeft); SetTop(talk, talkTop);
        skip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        SetLeft(skip, ActualWidth - skip.DesiredSize.Width - Edge); SetTop(skip, ActualHeight - skip.DesiredSize.Height - Edge);
        MoveGeemo(left, top, animate);
    }

    /// <summary>Where he and his words stand: beside the lit place on the side with room (right first), or in the middle without one. Always inside the window.</summary>
    internal static (double Left, double Top, double TalkLeft, double TalkTop) Place(Rect? target, Size area, double words)
    {
        var across = Size + Edge + BubbleWidth;
        double left, top, talkLeft, talkTop;
        if (target is { } place)
        {
            top = Math.Clamp(place.Y + place.Height / 2 - Size / 2, Edge, Math.Max(Edge, area.Height - Size - Edge));
            talkTop = Math.Clamp(top + Size / 2 - words / 2, Edge, Math.Max(Edge, area.Height - words - Edge));
            if (place.Right + Edge * 2 + across + Edge <= area.Width) { left = place.Right + Edge * 2; talkLeft = left + Size + Edge; }
            else if (place.Left - Edge * 2 - across >= Edge) { talkLeft = place.Left - Edge * 2 - across; left = talkLeft + BubbleWidth + Edge; }
            else
            {
                // No side has room (a small window): stand against the right edge, the words to his left.
                left = Math.Max(Edge, area.Width - Size - Edge);
                talkLeft = Math.Max(Edge, left - Edge - BubbleWidth);
            }
        }
        else
        {
            left = (area.Width - Size) / 2;
            top = Math.Max(Edge, (area.Height - Size - words) / 2);
            talkLeft = (area.Width - BubbleWidth) / 2;
            talkTop = top + Size + Edge;
        }
        return (left, top, talkLeft, talkTop);
    }

    private void MoveGeemo(double left, double top, bool animate)
    {
        var fromLeft = GetLeft(stand);
        var fromTop = GetTop(stand);
        stand.BeginAnimation(LeftProperty, null);
        stand.BeginAnimation(TopProperty, null);
        SetLeft(stand, left); SetTop(stand, top);
        var first = !placed;
        placed = true;
        if (!animate || !Moving()) return;
        if (first) { SwitchOn(); return; }
        if (Math.Abs(fromLeft - left) < 1 && Math.Abs(fromTop - top) < 1) return;
        var time = TimeSpan.FromMilliseconds(650);
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        stand.BeginAnimation(LeftProperty, new DoubleAnimation(fromLeft, left, time) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        // Up and over, then down onto the new spot.
        var arc = new DoubleAnimationUsingKeyFrames { Duration = time, FillBehavior = FillBehavior.Stop };
        arc.KeyFrames.Add(new LinearDoubleKeyFrame(fromTop, KeyTime.FromPercent(0)));
        arc.KeyFrames.Add(new EasingDoubleKeyFrame(Math.Max(0, Math.Min(fromTop, top) - 110), KeyTime.FromPercent(0.5), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
        arc.KeyFrames.Add(new EasingDoubleKeyFrame(top, KeyTime.FromPercent(1), new QuadraticEase { EasingMode = EasingMode.EaseIn }));
        stand.BeginAnimation(TopProperty, arc);
    }

    // Like an old monitor: a bright line that opens into the picture.
    private void SwitchOn()
    {
        var scale = new ScaleTransform(1, 1);
        stand.RenderTransform = scale;
        var time = TimeSpan.FromMilliseconds(520);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.03, 1, time) { BeginTime = TimeSpan.FromMilliseconds(180), EasingFunction = new BackEase { Amplitude = 0.5 } });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.2, 1, time) { EasingFunction = new CubicEase() });
    }
}
