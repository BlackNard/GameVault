using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>Geemo, the app's mascot (issue #121): an original vector drawing on a 256 × 256 grid. Its monitor is a letter G, its eyes are two text
/// cursors and an arcade joystick stands on its head. His colours follow the theme (<see cref="GeemoColours"/>).</summary>
public static class GeemoArt
{
    // The colours being painted with. Drawing happens on one thread at a time per call, so they are kept per thread.
    [ThreadStatic] private static Paint? paint;
    private sealed record Paint(Brush Screen, Brush Glass, Brush Body, Brush Dark, Brush Light, Brush Stick, Brush Violet, Brush Lilac, Brush Bone);
    private static Brush Screen => paint!.Screen;
    private static Brush Glass => paint!.Glass;
    private static Brush Body => paint!.Body;
    private static Brush Dark => paint!.Dark;
    private static Brush Light => paint!.Light;
    private static Brush Stick => paint!.Stick;
    private static Brush Violet => paint!.Violet;
    private static Brush Lilac => paint!.Lilac;
    private static Brush Bone => paint!.Bone;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(GeemoColours, GeemoMood, bool), DrawingImage> drawn = new();

    public static string BlinkKey(GeemoMood mood) => Key(mood) + "Blink";

    /// <summary>The resource a view names to show him in the current theme's colours.</summary>
    public static string Key(GeemoMood mood) => "Geemo" + mood;

    // The monitor: its centre, half width, half height and how square it is; then the shoulders, and the middle of the face.
    private const double X = 124, Y = 126, HalfWidth = 75, HalfHeight = 69, Squareness = 4.6, Left = X - HalfWidth, Right = X + HalfWidth, Arm = Y + 32, FaceX = X - 4, FaceY = Y - 9;

    private enum Eye { Bar, Tall, Low, Line, Up, Worry }
    private enum Mouth { Half, Flat, Open, Zigzag, Dots }
    private sealed record Look(Eye LeftEye, Eye RightEye, Mouth Mouth, double Joystick, double Lean = 0);

    private static Look For(GeemoMood mood) => mood switch
    {
        GeemoMood.Hello => new(Eye.Bar, Eye.Bar, Mouth.Half, -12),
        GeemoMood.Cheeky => new(Eye.Bar, Eye.Line, Mouth.Half, -24, 4),
        GeemoMood.Playing => new(Eye.Tall, Eye.Tall, Mouth.Open, 14),
        GeemoMood.Working => new(Eye.Low, Eye.Low, Mouth.Dots, -6),
        GeemoMood.Resting => new(Eye.Line, Eye.Line, Mouth.Flat, -76),
        GeemoMood.Problem => new(Eye.Worry, Eye.Worry, Mouth.Zigzag, 44),
        GeemoMood.Party => new(Eye.Up, Eye.Up, Mouth.Open, 12, -5),
        _ => new(Eye.Bar, Eye.Bar, Mouth.Half, -12)
    };

    public static DrawingImage Draw(GeemoMood mood, GeemoColours? colours = null, bool blink = false) =>
        drawn.GetOrAdd((colours ?? GeemoColours.Original, mood, blink), key => Render(key.Item2, key.Item1, key.Item3));

    private static DrawingImage Render(GeemoMood mood, GeemoColours c, bool blink)
    {
        paint = new(Frozen(c.Screen), Frozen(c.Glass), Frozen(c.Body), Frozen(c.Dark), Frozen(c.Light), Frozen(c.Stick), Frozen(c.Violet), Frozen(c.Lilac), Frozen(c.Bone));
        var look = For(mood);
        if (blink) look = look with { LeftEye = Eye.Line, RightEye = Eye.Line };
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // An invisible square keeps every mood the same size.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 256, 256));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, 256, 256)));
            dc.PushTransform(new TranslateTransform(0, 2));
            dc.PushTransform(new RotateTransform(look.Lean, X, 244));
            dc.PushTransform(new ScaleTransform(0.93, 0.93, X, 244));
            Foot(dc, X - 29, -1, 0);
            Foot(dc, X + 29, 1, mood == GeemoMood.Party ? 12 : 0);
            ArmsBehind(dc, mood);
            Joystick(dc, look.Joystick);
            Monitor(dc);
            DrawEye(dc, -1, look.LeftEye);
            DrawEye(dc, 1, look.RightEye);
            DrawMouth(dc, look.Mouth);
            Holding(dc, mood);
        }
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    // ---------- body ----------
    private static void Foot(DrawingContext dc, double x, int side, double lift)
    {
        var y = 240 - lift;
        Line(dc, $"M {N(x)},{N(Y + HalfHeight + 6)} L {N(x)},{N(y - 10)}", Dark, 14);
        Shape(dc, $"M {N(x - 11 * side)},{N(y)} L {N(x - 11 * side)},{N(y - 13)} L {N(x + 11 * side)},{N(y - 13)} L {N(x + 23 * side)},{N(y - 5)} L {N(x + 23 * side)},{N(y)} Z", Violet, 5);
    }

    private static void ArmsBehind(DrawingContext dc, GeemoMood mood)
    {
        void Draw(string path) => Line(dc, path, Dark, 13);
        string From(double x, double y, string rest) => $"M {N(x)},{N(y)} C {rest}";
        string P(double x, double y) => $"{N(x)},{N(y)}";
        var down = From(Left + 6, Arm, $"{P(Left - 20, Arm + 6)} {P(Left - 24, Arm + 24)} {P(Left - 20, Arm + 42)}");
        var raised = From(Right - 6, Arm + 4, $"{P(Right + 26, Arm + 4)} {P(Right + 30, Arm - 20)} {P(Right + 26, Arm - 44)}");
        switch (mood)
        {
            case GeemoMood.Playing or GeemoMood.Working:
                Draw(From(Left + 6, Arm - 4, $"{P(Left - 18, Arm)} {P(Left - 20, Arm + 16)} {P(Left - 12, Arm + 28)}"));
                Draw(From(Right - 6, Arm - 4, $"{P(Right + 22, Arm)} {P(Right + 24, Arm + 16)} {P(Right + 16, Arm + 28)}"));
                break;
            case GeemoMood.Party:
                Draw(From(Left + 6, Arm + 4, $"{P(Left - 22, Arm + 4)} {P(Left - 26, Arm - 20)} {P(Left - 20, Arm - 44)}"));
                Draw(raised);
                break;
            case GeemoMood.Hello: Draw(down); Draw(raised); break;
            case GeemoMood.Cheeky: Draw(down); Draw(From(Right - 6, Arm - 2, $"{P(Right + 34, Arm + 2)} {P(Right + 32, Arm + 30)} {P(Right - 2, Arm + 32)}")); break;
            case GeemoMood.Problem: Draw(down); Draw(From(Right - 6, Arm + 4, $"{P(Right + 38, Arm + 2)} {P(Right + 34, Arm - 64)} {P(Right + 2, Arm - 88)}")); break;
            default: Draw(down); Draw(From(Right - 6, Arm, $"{P(Right + 24, Arm + 6)} {P(Right + 28, Arm + 24)} {P(Right + 24, Arm + 42)}")); break;
        }
    }

    private static void Joystick(DrawingContext dc, double tilt)
    {
        const double x = X - 22, y = Y - HalfHeight - 12;
        dc.DrawRoundedRectangle(Dark, null, new Rect(x - 18, y - 10, 36, 18), 4, 4);
        dc.PushTransform(new RotateTransform(tilt, x, y - 2));
        Line(dc, $"M {N(x)},{N(y - 4)} L {N(x)},{N(y - 30)}", Stick, 9);
        dc.DrawEllipse(Light, null, new Point(x, y - 37), 15, 15);
        dc.Pop();
    }

    private static void Monitor(DrawingContext dc)
    {
        var points = Curve(HalfWidth, -38, -341);
        var end = points[^1];
        var letter = Path(points) + $" L {N(end.X - 25)},{N(end.Y)}";
        dc.PushTransform(new TranslateTransform(6, 6));
        Line(dc, letter, Dark, 25);
        dc.Pop();
        dc.DrawGeometry(Screen, null, Geometry.Parse(Path(Curve(HalfWidth, 0, 360)) + " Z"));
        Line(dc, Path(Curve(HalfWidth - 1, -30, 12)), Glass, 3);
        Line(dc, letter, Body, 25);
    }

    // ---------- face ----------
    private static void DrawEye(DrawingContext dc, int side, Eye eye)
    {
        double x = FaceX + side * 26, y = FaceY;
        void Bar(double left, double top, double width, double height) => dc.DrawRoundedRectangle(Light, null, new Rect(left, top, width, height), 2, 2);
        switch (eye)
        {
            case Eye.Tall: Bar(x - 6, y - 18, 12, 35); break;
            case Eye.Low: Bar(x - 5.5, y - 3, 11, 17); break;
            case Eye.Line: Bar(x - 11, y + 1, 22, 7); break;
            case Eye.Up: Line(dc, $"M {N(x - 10)},{N(y + 6)} L {N(x)},{N(y - 6)} L {N(x + 10)},{N(y + 6)}", Light, 7); break;
            case Eye.Worry:
                Bar(x - 5.5, y - 9, 11, 22);
                Line(dc, $"M {N(x - 10)},{N(y - 18 - 4 * side)} L {N(x + 10)},{N(y - 18 + 4 * side)}", Light, 6);
                break;
            default: Bar(x - 5.5, y - 15, 11, 29); break;
        }
    }

    private static void DrawMouth(DrawingContext dc, Mouth mouth)
    {
        double x = FaceX, y = FaceY + 31;
        switch (mouth)
        {
            case Mouth.Flat: Line(dc, $"M {N(x - 9)},{N(y)} L {N(x + 9)},{N(y)}", Light, 6); break;
            case Mouth.Open: Shape(dc, $"M {N(x - 14)},{N(y - 5)} L {N(x + 14)},{N(y - 5)} Q {N(x + 14)},{N(y + 11)} {N(x)},{N(y + 11)} Q {N(x - 14)},{N(y + 11)} {N(x - 14)},{N(y - 5)} Z", Light, 3); break;
            case Mouth.Zigzag: Line(dc, $"M {N(x - 15)},{N(y + 3)} L {N(x - 7)},{N(y - 3)} L {N(x)},{N(y + 3)} L {N(x + 7)},{N(y - 3)} L {N(x + 15)},{N(y + 3)}", Light, 6); break;
            case Mouth.Dots:
                for (var i = 0; i < 3; i++)
                {
                    dc.PushOpacity(i < 2 ? 1 : 0.4);
                    dc.DrawRoundedRectangle(Light, null, new Rect(x - 14 + i * 11, y - 3, 6, 6), 1, 1);
                    dc.Pop();
                }
                break;
            default: Line(dc, $"M {N(x - 11)},{N(y)} L {N(x + 5)},{N(y)} Q {N(x + 11)},{N(y)} {N(x + 13)},{N(y - 6)}", Light, 6); break;
        }
    }

    // ---------- in front: gamepad, save disk, sleep ----------
    private static void Holding(DrawingContext dc, GeemoMood mood)
    {
        if (mood == GeemoMood.Resting)
        {
            foreach (var (zx, zy, size) in new[] { (204.0, 30.0, 11.0), (224, 6, 15) })
                Line(dc, $"M {N(zx)},{N(zy)} L {N(zx + size)},{N(zy)} L {N(zx)},{N(zy + size)} L {N(zx + size)},{N(zy + size)}", Lilac, 4);
            return;
        }
        if (mood is not (GeemoMood.Playing or GeemoMood.Working)) return;
        double x = X + 2, y = Arm + 34, reach = mood == GeemoMood.Playing ? 45 : 25;
        Line(dc, $"M {N(Left - 12)},{N(Arm + 28)} C {N(Left - 8)},{N(Arm + 38)} {N(Left + 6)},{N(Arm + 40)} {N(x - reach)},{N(Arm + 38)}", Dark, 13);
        Line(dc, $"M {N(Right + 16)},{N(Arm + 28)} C {N(Right + 12)},{N(Arm + 38)} {N(Right - 2)},{N(Arm + 40)} {N(x + reach)},{N(Arm + 38)}", Dark, 13);
        if (mood == GeemoMood.Playing)
        {
            string P(double dx, double dy) => $"{N(x + dx)},{N(y + dy)}";
            dc.DrawGeometry(Bone, null, Geometry.Parse($"M {P(-36, -15)} L {P(36, -15)} C {P(52, -10)} {P(54, 22)} {P(42, 22)} C {P(30, 22)} {P(28, 11)} {P(18, 11)} L {P(-18, 11)} C {P(-28, 11)} {P(-30, 22)} {P(-42, 22)} C {P(-54, 22)} {P(-52, -10)} {P(-36, -15)} Z"));
            Line(dc, $"M {P(-29, -8)} L {P(-29, 4)} M {P(-35, -2)} L {P(-23, -2)}", Violet, 5);
            dc.DrawEllipse(Body, null, new Point(x + 24, y + 1), 4, 4);
            dc.DrawEllipse(Violet, null, new Point(x + 33, y - 6), 4, 4);
            return;
        }
        dc.DrawRoundedRectangle(Lilac, null, new Rect(x - 25, y - 24, 50, 48), 4, 4);
        dc.DrawRoundedRectangle(Bone, null, new Rect(x - 13, y - 24, 26, 16), 1, 1);
        dc.DrawRoundedRectangle(Violet, null, new Rect(x + 3, y - 22, 6, 11), 1, 1);
        dc.DrawRoundedRectangle(Bone, null, new Rect(x - 16, y + 2, 32, 22), 1, 1);
    }

    // ---------- helpers ----------
    /// <summary>Points along the monitor's outline, "neither square nor round", between two angles in degrees (0 is right, −90 is up).</summary>
    private static Point[] Curve(double halfWidth, double from, double to)
    {
        const int steps = 90;
        var points = new Point[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var angle = (from + (to - from) * i / steps) * Math.PI / 180;
            double c = Math.Cos(angle), s = Math.Sin(angle);
            points[i] = new(X + halfWidth * Math.CopySign(Math.Pow(Math.Abs(c), 2 / Squareness), c), Y + HalfHeight * Math.CopySign(Math.Pow(Math.Abs(s), 2 / Squareness), s));
        }
        return points;
    }

    private static string Path(Point[] points)
    {
        var text = new StringBuilder("M ");
        for (var i = 0; i < points.Length; i++) text.Append(i == 0 ? "" : " L ").Append(N(points[i].X)).Append(',').Append(N(points[i].Y));
        return text.ToString();
    }

    private static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    private static Pen Round(Brush brush, double width) => new(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
    private static void Line(DrawingContext dc, string path, Brush brush, double width) => dc.DrawGeometry(null, Round(brush, width), Geometry.Parse(path));
    private static void Shape(DrawingContext dc, string path, Brush brush, double edge) => dc.DrawGeometry(brush, Round(brush, edge), Geometry.Parse(path));

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
