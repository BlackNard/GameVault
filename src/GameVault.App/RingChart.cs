using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GameVault.Core;

namespace GameVault.App;

/// <summary>One part of a ring: its share (any unit) and what to write next to it.</summary>
internal sealed record RingSlice(string Name, double Weight, string Detail);

/// <summary>Rings (donut charts) for the Statistics page, drawn as plain shapes in theme colours, so they follow the theme and need nothing installed.</summary>
internal static class RingChart
{
    // Colours come from the theme: its accent, primary and warning colours, then fainter copies of them.
    private static readonly (string Key, double Opacity)[] Palette =
    [("AppAccent", 1), ("AppPrimary", 1), ("AppWarning", 1), ("AppAccent", 0.55), ("AppPrimary", 0.55), ("AppWarning", 0.55), ("AppText", 0.7), ("AppMuted", 0.8)];

    /// <summary>The start and sweep in degrees of each part, clockwise from the top. Parts without weight are left out; a gap separates neighbours.</summary>
    internal static (double Start, double Sweep)[] Angles(IReadOnlyList<double> weights, double gap)
    {
        var parts = weights.Where(w => w > 0).ToArray();
        var total = parts.Sum();
        if (total <= 0) return [];
        if (parts.Length == 1) return [(0, 360)];
        var result = new (double, double)[parts.Length];
        var at = 0.0;
        for (var i = 0; i < parts.Length; i++)
        {
            var sweep = parts[i] / total * 360;
            result[i] = (at + gap / 2, Math.Max(0.1, sweep - gap));
            at += sweep;
        }
        return result;
    }

    /// <summary>A ring segment from <paramref name="start"/> degrees (0 is the top, clockwise) over <paramref name="sweep"/> degrees.</summary>
    internal static Geometry Sector(double size, double thickness, double start, double sweep)
    {
        var centre = size / 2;
        var outer = centre;
        var inner = centre - thickness;
        if (sweep >= 359.99)
            return new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(centre, centre), outer, outer), new EllipseGeometry(new Point(centre, centre), inner, inner));
        static Point At(double centre, double radius, double degrees) =>
            new(centre + radius * Math.Sin(degrees * Math.PI / 180), centre - radius * Math.Cos(degrees * Math.PI / 180));
        var end = start + sweep;
        var big = sweep > 180;
        var figure = new PathFigure { StartPoint = At(centre, outer, start), IsClosed = true };
        figure.Segments.Add(new ArcSegment(At(centre, outer, end), new Size(outer, outer), 0, big, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(At(centre, inner, end), true));
        figure.Segments.Add(new ArcSegment(At(centre, inner, start), new Size(inner, inner), 0, big, SweepDirection.Counterclockwise, true));
        var geometry = new PathGeometry([figure]);
        geometry.Freeze();
        return geometry;
    }

    private static Path Segment(double size, double thickness, (double Start, double Sweep) angle, string key, double opacity, string name)
    {
        var path = new Path { Data = Sector(size, thickness, angle.Start, angle.Sweep), Opacity = opacity, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(1, 1) };
        path.SetResourceReference(Shape.FillProperty, key);
        AutomationProperties.SetName(path, name);
        return path;
    }

    private static TextBlock Text(string text, double size, bool muted, FontWeight? weight = null)
    {
        var block = new TextBlock { Text = text, FontSize = size, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = weight ?? FontWeights.Normal };
        if (muted) block.SetResourceReference(TextBlock.ForegroundProperty, "AppMuted");
        return block;
    }

    /// <summary>The middle of a ring: a figure with up to two lines under it. It shows the total until a part is hovered.</summary>
    private sealed class Centre
    {
        private readonly TextBlock top, middle, low;
        private readonly (string, string, string) resting;
        public Centre(Grid disc, double size, string topText, string middleText)
        {
            top = Text(topText, Math.Max(14, size / 8), false, FontWeights.SemiBold);
            middle = Text(middleText, 11, true);
            low = Text("", 11, true);
            resting = (topText, middleText, "");
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = size * 0.6, IsHitTestVisible = false };
            panel.Children.Add(top);
            panel.Children.Add(middle);
            panel.Children.Add(low);
            disc.Children.Add(panel);
            Show(resting);
        }
        public void Show((string Top, string Middle, string Low) lines)
        {
            top.Text = lines.Top;
            middle.Text = lines.Middle;
            low.Text = lines.Low;
            middle.Visibility = lines.Middle.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            low.Visibility = lines.Low.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        public void Reset() => Show(resting);
    }

    /// <summary>Hovering a part lifts it, steps the others back and writes its figures in the middle; leaving restores the ring.</summary>
    private static void Wire(IReadOnlyList<Path> parts, IReadOnlyList<double> resting, Centre centre, Func<int, (string, string, string)> figures)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            var at = i;
            parts[i].MouseEnter += (_, _) =>
            {
                for (var j = 0; j < parts.Count; j++)
                {
                    parts[j].Opacity = j == at ? 1 : resting[j] * 0.3;
                    var scale = (ScaleTransform)parts[j].RenderTransform;
                    scale.ScaleX = scale.ScaleY = j == at ? 1.06 : 1;
                }
                centre.Show(figures(at));
            };
            parts[i].MouseLeave += (_, _) =>
            {
                for (var j = 0; j < parts.Count; j++)
                {
                    parts[j].Opacity = resting[j];
                    var scale = (ScaleTransform)parts[j].RenderTransform;
                    scale.ScaleX = scale.ScaleY = 1;
                }
                centre.Reset();
            };
        }
    }

    /// <summary>A ring of the parts, the figure in the middle. Hover a part to see its name, time and share there.</summary>
    internal static FrameworkElement Build(IReadOnlyList<RingSlice> slices, string centreTop, string centreBottom, double size)
    {
        var parts = slices.Where(s => s.Weight > 0).ToArray();
        var total = parts.Sum(s => s.Weight);
        var angles = Angles(parts.Select(s => s.Weight).ToArray(), gap: 2);
        var thickness = Math.Max(14, size * 0.17);
        var disc = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, 28, 14), HorizontalAlignment = HorizontalAlignment.Left };
        var paths = new List<Path>();
        var resting = new List<double>();
        for (var i = 0; i < parts.Length; i++)
        {
            var (key, opacity) = Palette[i % Palette.Length];
            var path = Segment(size, thickness, angles[i], key, opacity, $"{parts[i].Name}: {parts[i].Detail}");
            disc.Children.Add(path);
            paths.Add(path);
            resting.Add(opacity);
        }
        var centre = new Centre(disc, size, parts.Length == 0 ? "—" : centreTop, parts.Length == 0 ? "Nothing played." : centreBottom);
        Wire(paths, resting, centre, i => (parts[i].Detail, parts[i].Name, (parts[i].Weight / total).ToString("P0", CultureInfo.CurrentCulture)));
        AutomationProperties.SetName(disc, string.Join("; ", parts.Select(s => $"{s.Name}: {s.Detail}")));
        return disc;
    }

    /// <summary>The 24 hours of the day as a ring, the hour of midnight at the top; the busier an hour, the stronger its colour.</summary>
    internal static FrameworkElement Clock(IReadOnlyList<long> hours, double size)
    {
        var busiest = hours.Count == 0 ? 0 : hours.Max();
        var peak = busiest == 0 ? -1 : hours.ToList().IndexOf(busiest);
        var thickness = Math.Max(16, size * 0.2);
        var disc = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var paths = new List<Path>();
        var resting = new List<double>();
        for (var hour = 0; hour < hours.Count; hour++)
        {
            var level = PlayStatistics.Level(hours[hour], busiest);
            var opacity = level switch { 0 => 0.7, 1 => 0.3, 2 => 0.5, 3 => 0.75, _ => 1 };
            var path = Segment(size, thickness, (hour * 15 + 0.75, 13.5), level == 0 ? "AppLine" : "AppAccent", opacity, $"{hour:00}:00 to {(hour + 1) % 24:00}:00: {StatisticsView.Duration(hours[hour])}");
            disc.Children.Add(path);
            paths.Add(path);
            resting.Add(opacity);
        }
        var centre = new Centre(disc, size, peak < 0 ? "—" : $"{peak:00}:00", peak < 0 ? "" : "Busiest hour");
        Wire(paths, resting, centre, h => (StatisticsView.Duration(hours[h]), $"{h:00}:00 to {(h + 1) % 24:00}:00", ""));
        var frame = new Grid { Width = size + 44, Height = size + 30, Margin = new Thickness(0, 0, 28, 14), HorizontalAlignment = HorizontalAlignment.Left };
        frame.Children.Add(disc);
        foreach (var (label, h, v) in new[] { ("00", HorizontalAlignment.Center, VerticalAlignment.Top), ("06", HorizontalAlignment.Right, VerticalAlignment.Center), ("12", HorizontalAlignment.Center, VerticalAlignment.Bottom), ("18", HorizontalAlignment.Left, VerticalAlignment.Center) })
        {
            var mark = Text(label, 11, true);
            mark.HorizontalAlignment = h;
            mark.VerticalAlignment = v;
            mark.IsHitTestVisible = false;
            frame.Children.Add(mark);
        }
        AutomationProperties.SetName(frame, peak < 0 ? "Nothing played in this period." : $"Busiest hour {peak:00}:00 ({StatisticsView.Duration(busiest)})");
        return frame;
    }

    /// <summary>All the words a ring shows (for tests).</summary>
    internal static string Text(DependencyObject root)
    {
        var words = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is TextBlock text) words.Add(text.Text);
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) Walk(child);
        }
        Walk(root);
        return string.Join(" | ", words);
    }

    /// <summary>The coloured parts of a ring, in order (for tests).</summary>
    internal static Path[] Slices(DependencyObject root) => [.. LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().SelectMany(c => c is Path path ? [path] : Slices(c))];
}
