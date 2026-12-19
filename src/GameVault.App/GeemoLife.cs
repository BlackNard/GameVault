using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// Brings every picture of Geemo to life: mark an image with <c>local:GeemoLife.Mood</c>. He keeps moving in the way of his mood and
/// does small things now and then, only while his window is the one in front, and as much as the player chose.
/// </summary>
public static class GeemoLife
{
    public static readonly DependencyProperty MoodProperty = DependencyProperty.RegisterAttached("Mood", typeof(GeemoMood?), typeof(GeemoLife),
        new PropertyMetadata(null, (d, e) => { if (d is Image image && e.NewValue is GeemoMood mood) Show(image, mood); }));

    public static GeemoMood? GetMood(DependencyObject image) => (GeemoMood?)image.GetValue(MoodProperty);
    public static void SetMood(DependencyObject image, GeemoMood? mood) => image.SetValue(MoodProperty, mood);

    /// <summary>The player's choice; Reduce motion and the Windows setting still overrule it.</summary>
    public static GeemoMovement Chosen { get; set; } = GeemoMovement.Lively;
    private static GeemoMovement Level => GeemoMovements.Level(Chosen, Motion.ReduceMotion, SystemParameters.ClientAreaAnimation);

    private static readonly List<WeakReference<Image>> alive = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Image, string> moving = new();
    private static DispatcherTimer? antics;

    private static void Show(Image image, GeemoMood mood)
    {
        image.SetResourceReference(Image.SourceProperty, GeemoArt.Key(mood));
        if (!alive.Any(w => w.TryGetTarget(out var other) && ReferenceEquals(other, image)))
        {
            alive.Add(new(image));
            image.Loaded += (_, _) => Refresh(image);
            image.IsVisibleChanged += (_, _) => Refresh(image);
        }
        Refresh(image);
        if (antics is not null) return;
        antics = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
        antics.Tick += (_, _) => { antics.Interval = TimeSpan.FromSeconds(Level == GeemoMovement.Lively ? 3 + Random.Shared.Next(4) : 4 + Random.Shared.Next(5)); Play(); };
        antics.Start();
    }

    private static bool InFront(Image image) => image.IsVisible && Window.GetWindow(image) is { IsActive: true };

    /// <summary>Starts or stops the steady movement after something changed: his mood, the setting or the window.</summary>
    public static void Refresh()
    {
        alive.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var reference in alive) if (reference.TryGetTarget(out var image)) Refresh(image);
    }

    private static void Refresh(Image image)
    {
        if (GetMood(image) is not { } mood) return;
        var level = InFront(image) ? Level : GeemoMovement.Still;
        var wanted = $"{mood}/{level}";
        if (moving.TryGetValue(image, out var now) && now == wanted) return;
        moving.AddOrUpdate(image, wanted);
        Move(image, mood, level);
    }

    /// <summary>Puts the mood's steady movement on the picture, or takes all movement off it.</summary>
    internal static void Move(Image image, GeemoMood mood, GeemoMovement level)
    {
        var (scale, turn, shift) = Parts(image);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        turn.BeginAnimation(RotateTransform.AngleProperty, null);
        shift.BeginAnimation(TranslateTransform.YProperty, null);
        if (level != GeemoMovement.Lively) return;
        var loop = GeemoMovements.Loop(mood);
        if (loop.Bob > 0) shift.BeginAnimation(TranslateTransform.YProperty, Forever(0, -loop.Bob, loop.Milliseconds));
        if (loop.Sway > 0) turn.BeginAnimation(RotateTransform.AngleProperty, Forever(-loop.Sway, loop.Sway, loop.Milliseconds * 2));
        if (loop.Breathe > 0) scale.BeginAnimation(ScaleTransform.ScaleYProperty, Forever(1, 1 + loop.Breathe, loop.Milliseconds));
    }

    private static DoubleAnimation Forever(double from, double to, int milliseconds)
    {
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(milliseconds))
        { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        Timeline.SetDesiredFrameRate(animation, 30);   // smooth enough, and half the work
        return animation;
    }

    private static (ScaleTransform, RotateTransform, TranslateTransform) Parts(Image image)
    {
        if (image.RenderTransform is not TransformGroup { IsFrozen: false, Children: [ScaleTransform, RotateTransform, TranslateTransform] })
        {
            image.RenderTransformOrigin = new Point(0.5, 1);
            image.RenderTransform = new TransformGroup { Children = { new ScaleTransform(), new RotateTransform(), new TranslateTransform() } };
        }
        var parts = ((TransformGroup)image.RenderTransform).Children;
        return ((ScaleTransform)parts[0], (RotateTransform)parts[1], (TranslateTransform)parts[2]);
    }

    private static void Play()
    {
        Refresh();
        foreach (var reference in alive)
        {
            if (!reference.TryGetTarget(out var image) || !InFront(image) || GetMood(image) is not { } mood) continue;
            if (GeemoMovements.Antic(mood, Level, Random.Shared.Next(1000)) is { } antic) Do(image, mood, antic);
        }
    }

    /// <summary>A jump, for when something went well.</summary>
    public static void Hop(Image image)
    {
        if (Level == GeemoMovement.Still || GetMood(image) is null) return;
        Once(Parts(image).Item1, ScaleTransform.ScaleXProperty, 1.08, 160);
        var jump = new DoubleAnimation(-14, TimeSpan.FromMilliseconds(180)) { AutoReverse = true, FillBehavior = FillBehavior.Stop, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        jump.Completed += (_, _) => { moving.Remove(image); Refresh(image); };   // back to the steady movement
        Parts(image).Item3.BeginAnimation(TranslateTransform.YProperty, jump);
    }

    private static void Once(Animatable part, DependencyProperty property, double to, int milliseconds) =>
        part.BeginAnimation(property, new DoubleAnimation(to, TimeSpan.FromMilliseconds(milliseconds)) { AutoReverse = true, FillBehavior = FillBehavior.Stop });

    private static async void Do(Image image, GeemoMood mood, GeemoAntic antic)
    {
        switch (antic)
        {
            case GeemoAntic.Hop: Hop(image); return;
            case GeemoAntic.Tilt: Once(Parts(image).Item1, ScaleTransform.ScaleXProperty, 0.9, 260); return;
            case GeemoAntic.Wiggle:
                var wiggle = new DoubleAnimation(-6, 6, TimeSpan.FromMilliseconds(90)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3), FillBehavior = FillBehavior.Stop };
                Parts(image).Item3.BeginAnimation(TranslateTransform.XProperty, wiggle);
                return;
        }
        // The other antics are a short change of face, then back to the mood's own.
        image.SetResourceReference(Image.SourceProperty, antic switch
        {
            GeemoAntic.Wink => GeemoArt.Key(GeemoMood.Cheeky),
            GeemoAntic.Wave => GeemoArt.Key(GeemoMood.Hello),
            _ => GeemoArt.BlinkKey(mood),
        });
        await Task.Delay(antic == GeemoAntic.Blink ? 140 : 900);
        if (GetMood(image) is { } back) image.SetResourceReference(Image.SourceProperty, GeemoArt.Key(back));
    }
}
