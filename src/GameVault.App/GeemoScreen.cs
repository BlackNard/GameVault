using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// Geemo beside a small screen he types on. The screen keeps its own colours in every theme, so it reads in light ones too.
/// The part not typed yet is there but invisible, so nothing moves while it types; a click shows the rest at once.
/// </summary>
public sealed class GeemoScreen : UserControl
{
    private readonly Run typed = new();
    private readonly Run rest = new() { Foreground = Brushes.Transparent };
    private readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(TypingRules.MillisecondsPerLetter) };
    private readonly Stopwatch clock = new();
    private string line = "";

    /// <summary>The screen's own colours, also used by his notices; High Contrast uses the system's.</summary>
    public static Brush ScreenBrush { get; } = SystemParameters.HighContrast ? SystemColors.WindowBrush : Frozen(0x1C, 0x15, 0x29, 0xFF);
    public static Brush EdgeBrush { get; } = SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Frozen(0x7A, 0x67, 0x44, 0xFF);
    public static Brush AmberBrush { get; } = SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Frozen(0xE9, 0xC0, 0x78, 0xFF);
    public static Brush SoftBrush { get; } = SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Frozen(0xD8, 0xCB, 0xB5, 0xFF);
    public static Brush ProblemBrush { get; } = SystemParameters.HighContrast ? SystemColors.HighlightBrush : Frozen(0xFF, 0x8A, 0x70, 0xFF);

    private readonly TextBlock words;
    private readonly Image? picture;
    internal void Face(GeemoMood mood) { if (picture is not null) GeemoLife.SetMood(picture, mood); }
    internal Image? Picture => picture;
    internal int Rank { set { if (picture is not null) GeemoLife.SetRank(picture, value); } }
    /// <summary>How many lines of words the screen has room for.</summary>
    internal int Lines { set => words.MaxHeight = value * 22; }

    internal Func<bool> Animate { get; set; } = () => Motion.Enabled;
    internal string Shown => typed.Text;

    public GeemoScreen() : this(true) { }

    /// <summary>A screen that already has its line: for welcome and empty pages built in code.</summary>
    public static GeemoScreen Saying(string words, double bottom = 16)
    {
        var screen = new GeemoScreen { Lines = 3, MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, bottom) };
        screen.Say(words);
        return screen;
    }

    public GeemoScreen(bool mascot)
    {
        Focusable = false;
        var text = new TextBlock { FontSize = 17, LineHeight = 22, MaxHeight = 44, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis };
        words = text;
        text.Inlines.Add(typed); text.Inlines.Add(rest);
        text.SetResourceReference(TextElement.FontFamilyProperty, "AppGeemoFont");
        var contrast = SystemParameters.HighContrast;
        text.Foreground = contrast ? SystemColors.WindowTextBrush : Frozen(0xE9, 0xC0, 0x78, 0xFF);
        var inside = new Grid();
        inside.Children.Add(new Border { Padding = new Thickness(14, 8, 14, 8), Child = text });
        if (!contrast) inside.Children.Add(new Rectangle { Fill = ScanLines(), IsHitTestVisible = false });
        var screen = new Border
        {
            Background = contrast ? SystemColors.WindowBrush : Frozen(0x1C, 0x15, 0x29, 0xFF),
            BorderBrush = contrast ? SystemColors.WindowTextBrush : Frozen(0x7A, 0x67, 0x44, 0xFF),
            BorderThickness = new Thickness(2), Child = inside, VerticalAlignment = VerticalAlignment.Center,
        };
        screen.SetResourceReference(Border.CornerRadiusProperty, "AppRadius");
        screen.MouseLeftButtonUp += (_, _) => ShowAll();
        var row = new DockPanel();
        var geemo = new Image { Width = 44, Height = 52, Margin = new Thickness(0, 0, 10, 0) };
        GeemoLife.SetMood(geemo, GeemoMood.Idle);
        DockPanel.SetDock(geemo, Dock.Left);
        if (mascot)
        {
            row.Children.Add(geemo);
            picture = geemo;
            GeemoLife.SetBody(geemo, this);
            GeemoLife.SetRank(geemo, GeemoStage.PageMiddle);
        }
        row.Children.Add(screen);
        Content = row;
        timer.Tick += (_, _) => Type(TypingRules.Visible(clock.Elapsed, line.Length));
        Unloaded += (_, _) => ShowAll();
    }

    /// <summary>Types a new line. The line already on the screen is left as it is.</summary>
    public void Say(string words)
    {
        if (words == line) return;
        line = words;
        AutomationProperties.SetName(this, line);
        if (!Animate()) { ShowAll(); return; }
        Type(0);
        clock.Restart();
        timer.Start();
    }

    public void ShowAll() => Type(line.Length);

    private void Type(int letters)
    {
        typed.Text = line[..letters];
        rest.Text = line[letters..];
        if (letters == line.Length) timer.Stop();
    }

    private static SolidColorBrush Frozen(byte r, byte g, byte b, byte a)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static DrawingBrush ScanLines()
    {
        var brush = new DrawingBrush(new GeometryDrawing(Frozen(0xE9, 0xC0, 0x78, 0x0D), null, new RectangleGeometry(new Rect(0, 0, 4, 1))))
        { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 4, 4), ViewportUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 4, 4), ViewboxUnits = BrushMappingMode.Absolute };
        brush.Freeze();
        return brush;
    }
}
