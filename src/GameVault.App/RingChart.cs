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

    private static Path Segment(double size, double thickness, (double Start, double Sweep) angle, string key, double opacity, string tip)
    {
        var path = new Path { Data = Sector(size, thickness, angle.Start, angle.Sweep), Opacity = opacity, ToolTip = tip };
        path.SetResourceReference(Shape.FillProperty, key);
        return path;
    }

    private static TextBlock Text(string text, double size, bool muted, FontWeight? weight = null)
    {
        var block = new TextBlock { Text = text, FontSize = size, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = weight ?? FontWeights.Normal };
        if (muted) block.SetResourceReference(TextBlock.ForegroundProperty, "AppMuted");
        return block;
    }

    private static Grid Disc(double size, string top, string bottom)
    {
        var grid = new Grid { Width = size, Height = size };
        var centre = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = size * 0.58 };
        centre.Children.Add(Text(top, Math.Max(14, size / 8), false, FontWeights.SemiBold));
        if (bottom.Length > 0) centre.Children.Add(Text(bottom, 11, true));
        grid.Children.Add(centre);
        return grid;
    }

    /// <summary>A ring with its legend: a swatch, the name, the share and the detail for every part, and the figure in the middle.</summary>
    internal static FrameworkElement Build(IReadOnlyList<RingSlice> slices, string centreTop, string centreBottom, double size)
    {
        var parts = slices.Where(s => s.Weight > 0).ToArray();
        var total = parts.Sum(s => s.Weight);
        var angles = Angles(parts.Select(s => s.Weight).ToArray(), gap: 2);
        var thickness = Math.Max(14, size * 0.17);
        var disc = Disc(size, centreTop, centreBottom);
        var legend = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0), MinWidth = 170, MaxWidth = 260 };
        for (var i = 0; i < parts.Length; i++)
        {
            var (key, opacity) = Palette[i % Palette.Length];
            var share = (parts[i].Weight / total).ToString("P0", CultureInfo.CurrentCulture);
            disc.Children.Insert(i, Segment(size, thickness, angles[i], key, opacity, $"{parts[i].Name}: {parts[i].Detail} ({share})"));
            var swatch = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Opacity = opacity, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            swatch.SetResourceReference(Border.BackgroundProperty, key);
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 6), ToolTip = $"{parts[i].Name}: {parts[i].Detail}" };
            line.Children.Add(swatch);
            var percent = Text(share, 13, true);
            percent.Margin = new Thickness(10, 0, 0, 0);
            DockPanel.SetDock(percent, Dock.Right);
            line.Children.Add(percent);
            var name = Text(parts[i].Name, 13, false);
            name.TextAlignment = TextAlignment.Left;
            line.Children.Add(name);
            legend.Children.Add(line);
        }
        if (parts.Length == 0) legend.Children.Add(Text("Nothing played.", 13, true));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 28, 14), HorizontalAlignment = HorizontalAlignment.Left };
        row.Children.Add(disc);
        row.Children.Add(legend);
        AutomationProperties.SetName(row, string.Join("; ", parts.Select(s => $"{s.Name}: {s.Detail}")));
        return row;
    }

    /// <summary>The 24 hours of the day as a ring, the hour of midnight at the top; the busier an hour, the stronger its colour.</summary>
    internal static FrameworkElement Clock(IReadOnlyList<long> hours, double size)
    {
        var busiest = hours.Count == 0 ? 0 : hours.Max();
        var peak = busiest == 0 ? -1 : hours.ToList().IndexOf(busiest);
        var disc = Disc(size, peak < 0 ? "—" : $"{peak:00}:00", peak < 0 ? "" : "Busiest hour");
        var thickness = Math.Max(16, size * 0.2);
        for (var hour = 0; hour < hours.Count; hour++)
        {
            var level = PlayStatistics.Level(hours[hour], busiest);
            var tip = $"{hour:00}:00 to {(hour + 1) % 24:00}:00: {StatisticsView.Duration(hours[hour])}";
            var segment = Segment(size, thickness, (hour * 15 + 0.75, 13.5), level == 0 ? "AppLine" : "AppAccent", level switch { 0 => 0.7, 1 => 0.3, 2 => 0.5, 3 => 0.75, _ => 1 }, tip);
            AutomationProperties.SetName(segment, tip);
            disc.Children.Insert(hour, segment);
        }
        var frame = new Grid { Width = size + 44, Height = size + 30, Margin = new Thickness(0, 0, 28, 14), HorizontalAlignment = HorizontalAlignment.Left };
        disc.HorizontalAlignment = HorizontalAlignment.Center;
        disc.VerticalAlignment = VerticalAlignment.Center;
        frame.Children.Add(disc);
        foreach (var (label, h, v) in new[] { ("00", HorizontalAlignment.Center, VerticalAlignment.Top), ("06", HorizontalAlignment.Right, VerticalAlignment.Center), ("12", HorizontalAlignment.Center, VerticalAlignment.Bottom), ("18", HorizontalAlignment.Left, VerticalAlignment.Center) })
        {
            var mark = Text(label, 11, true);
            mark.HorizontalAlignment = h;
            mark.VerticalAlignment = v;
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

    internal static int Segments(DependencyObject root) => LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().Sum(c => c is Path ? 1 : Segments(c));
}
