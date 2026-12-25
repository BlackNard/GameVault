using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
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

    private static Grid Disc(double size, string top, string bottom)
    {
        var grid = new Grid { Width = size, Height = size };
        var centre = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = size * 0.58, IsHitTestVisible = false };
        centre.Children.Add(Text(top, Math.Max(14, size / 8), false, FontWeights.SemiBold));
        if (bottom.Length > 0) centre.Children.Add(Text(bottom, 11, true));
        grid.Children.Add(centre);
        return grid;
    }

    /// <summary>What hovering a part shows: the figures, Geemo's opinion and the mood he has about it.</summary>
    private sealed record Figures(string Headline, string Opinion, GeemoMood Mood);

    /// <summary>A small card with Geemo's face that follows the pointer while a part is hovered. It never takes the pointer, so it cannot make the part flicker.</summary>
    private static Popup Card()
    {
        var face = new Image { Width = 40, Height = 40, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top, Name = "Face" };
        var headline = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxWidth = 240, Name = "Headline" };
        var opinion = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 240, Margin = new Thickness(0, 2, 0, 0), FontSize = 13, Name = "Opinion" };
        opinion.SetResourceReference(TextBlock.ForegroundProperty, "AppMuted");
        var texts = new StackPanel();
        texts.Children.Add(headline);
        texts.Children.Add(opinion);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(face);
        row.Children.Add(texts);
        var card = new Border { Child = row, Padding = new Thickness(12, 10, 14, 10), BorderThickness = new Thickness(1), IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 3, Opacity = 0.5 } }.Rounded();
        card.SetResourceReference(Border.BackgroundProperty, "AppSurface");
        card.SetResourceReference(Border.BorderBrushProperty, "AppAccent");
        card.SetResourceReference(TextElement.ForegroundProperty, "AppText");
        return new Popup { Child = card, AllowsTransparency = true, Placement = PlacementMode.Relative, StaysOpen = true, IsHitTestVisible = false };
    }

    private static void Fill(Popup card, Figures figures)
    {
        var row = (StackPanel)((Border)card.Child).Child;
        ((Image)row.Children[0]).SetResourceReference(Image.SourceProperty, GeemoArt.Key(figures.Mood));
        var texts = (StackPanel)row.Children[1];
        ((TextBlock)texts.Children[0]).Text = figures.Headline;
        ((TextBlock)texts.Children[1]).Text = figures.Opinion;
    }

    /// <summary>Hovering a part (or its name in the list) lifts it, steps the others back and opens Geemo's card beside the pointer; leaving restores the ring.</summary>
    private static void Wire(Grid disc, IReadOnlyList<Path> parts, IReadOnlyList<double> resting, IReadOnlyList<IReadOnlyList<FrameworkElement>> regions, Func<int, Figures> figures)
    {
        var card = Card();
        disc.Children.Add(card);
        void Follow(FrameworkElement region, System.Windows.Input.MouseEventArgs e)
        {
            var at = e.GetPosition(region);
            card.PlacementTarget = region;
            card.HorizontalOffset = at.X + 18;
            card.VerticalOffset = at.Y + 18;
        }
        for (var i = 0; i < parts.Count; i++)
        {
            var at = i;
            foreach (var region in regions[i])
            {
                region.MouseEnter += (_, e) =>
                {
                    for (var j = 0; j < parts.Count; j++)
                    {
                        parts[j].Opacity = j == at ? 1 : resting[j] * 0.3;
                        var scale = (ScaleTransform)parts[j].RenderTransform;
                        scale.ScaleX = scale.ScaleY = j == at ? 1.06 : 1;
                    }
                    Fill(card, figures(at));
                    Follow(region, e);
                    card.IsOpen = true;
                    card.Tag = true;
                };
                region.MouseMove += (_, e) => Follow(region, e);
                region.MouseLeave += (_, _) =>
                {
                    for (var j = 0; j < parts.Count; j++)
                    {
                        parts[j].Opacity = resting[j];
                        var scale = (ScaleTransform)parts[j].RenderTransform;
                        scale.ScaleX = scale.ScaleY = 1;
                    }
                    card.IsOpen = false;
                    card.Tag = false;
                };
            }
        }
    }

    /// <summary>A ring of the parts with the total in the middle and a list beside it. Hover a part, or its name, for the figures and Geemo's opinion.</summary>
    internal static FrameworkElement Build(IReadOnlyList<RingSlice> slices, string centreTop, string centreBottom, double size)
    {
        var parts = slices.Where(s => s.Weight > 0).ToArray();
        var total = parts.Sum(s => s.Weight);
        var angles = Angles(parts.Select(s => s.Weight).ToArray(), gap: 2);
        var thickness = Math.Max(14, size * 0.17);
        var disc = Disc(size, parts.Length == 0 ? "—" : centreTop, parts.Length == 0 ? "Nothing played." : centreBottom);
        var legend = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0), MinWidth = 170, MaxWidth = 260 };
        var paths = new List<Path>();
        var resting = new List<double>();
        var regions = new List<IReadOnlyList<FrameworkElement>>();
        for (var i = 0; i < parts.Length; i++)
        {
            var (key, opacity) = Palette[i % Palette.Length];
            var share = (parts[i].Weight / total).ToString("P0", CultureInfo.CurrentCulture);
            var path = Segment(size, thickness, angles[i], key, opacity, $"{parts[i].Name}: {parts[i].Detail}");
            disc.Children.Insert(i, path);
            paths.Add(path);
            resting.Add(opacity);
            var swatch = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Opacity = opacity, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            swatch.SetResourceReference(Border.BackgroundProperty, key);
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent };
            line.Children.Add(swatch);
            var percent = Text(share, 13, true);
            percent.Margin = new Thickness(10, 0, 0, 0);
            DockPanel.SetDock(percent, Dock.Right);
            line.Children.Add(percent);
            var name = Text(parts[i].Name, 13, false);
            name.TextAlignment = TextAlignment.Left;
            line.Children.Add(name);
            legend.Children.Add(line);
            regions.Add([path, line]);
        }
        Wire(disc, paths, resting, regions, i =>
        {
            var fraction = parts[i].Weight / total;
            return new Figures($"{parts[i].Name} · {parts[i].Detail} · {fraction.ToString("P0", CultureInfo.CurrentCulture)}",
                GeemoOpinions.OnShare(parts[i].Name, fraction, i, GeemoOpinions.Pick(parts[i].Name)),
                fraction >= 0.5 ? GeemoMood.Party : fraction >= 0.1 ? GeemoMood.Hello : GeemoMood.Cheeky);
        });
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
        var thickness = Math.Max(16, size * 0.2);
        var disc = Disc(size, peak < 0 ? "—" : $"{peak:00}:00", peak < 0 ? "" : "Busiest hour");
        disc.HorizontalAlignment = HorizontalAlignment.Center;
        disc.VerticalAlignment = VerticalAlignment.Center;
        var paths = new List<Path>();
        var resting = new List<double>();
        var regions = new List<IReadOnlyList<FrameworkElement>>();
        for (var hour = 0; hour < hours.Count; hour++)
        {
            var level = PlayStatistics.Level(hours[hour], busiest);
            var opacity = level switch { 0 => 0.7, 1 => 0.3, 2 => 0.5, 3 => 0.75, _ => 1 };
            var path = Segment(size, thickness, (hour * 15 + 0.75, 13.5), level == 0 ? "AppLine" : "AppAccent", opacity, $"{hour:00}:00 to {(hour + 1) % 24:00}:00: {StatisticsView.Duration(hours[hour])}");
            disc.Children.Insert(hour, path);
            paths.Add(path);
            resting.Add(opacity);
            regions.Add([path]);
        }
        Wire(disc, paths, resting, regions, h => new Figures($"{h:00}:00 to {(h + 1) % 24:00}:00 · {StatisticsView.Duration(hours[h])}",
            GeemoOpinions.OnHour(h, hours[h], h == peak), hours[h] == 0 ? GeemoMood.Resting : h == peak ? GeemoMood.Party : GeemoMood.Hello));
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

    /// <summary>The words on Geemo's card of a ring, and whether it is open (for tests).</summary>
    internal static (bool Open, string Words) CardOf(DependencyObject root)
    {
        var popup = Descendants(root).OfType<Popup>().Single();
        return (popup.Tag is true, string.Join(" | ", Descendants(popup.Child).OfType<TextBlock>().Select(t => t.Text)));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject node)
    {
        yield return node;
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach (var deeper in Descendants(child)) yield return deeper;
    }

    /// <summary>All the words a ring shows (for tests).</summary>
    internal static string Text(DependencyObject root)
    {
        var words = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is TextBlock text) words.Add(text.Text);
            if (node is Popup) return;
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) Walk(child);
        }
        Walk(root);
        return string.Join(" | ", words);
    }

    /// <summary>The coloured parts of a ring, in order (for tests).</summary>
    internal static Path[] Slices(DependencyObject root) => [.. LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().SelectMany(c => c is Path path ? [path] : Slices(c))];
}
