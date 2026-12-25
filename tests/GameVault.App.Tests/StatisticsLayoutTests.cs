using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;
using GameVault.Infrastructure.Library;

namespace GameVault.App.Tests;

/// <summary>The Statistics page uses the width it is given and nothing is cut off, from a small laptop to a wide monitor (a 24 inch 1080p screen at 125% is 1536 units wide).</summary>
public sealed class StatisticsLayoutTests
{
    private static StatisticsData Sample()
    {
        var today = new DateOnly(2026, 12, 25);
        GamePlay Game(string name, string genre, long seconds, int hour) => new(Guid.NewGuid(), name, false,
            [new ActivityBucket(today, seconds)], [today], 0, [new PlaySpan(today.ToDateTime(new TimeOnly(hour, 0)), seconds)], [genre], GameStatus.Playing);
        return new StatisticsData([Game("Blender 5.2", "Tool", 3600, 21), Game("Dragons Dogma 2", "RPG", 5400, 9), Game("Signalis", "Horror", 1800, 14),
            Game("Game four", "RPG", 900, 22), Game("Game five", "Racing", 600, 23), Game("Game six", "Puzzle", 300, 8), Game("Game seven", "Puzzle", 200, 8)], false, []);
    }

    private static void OnSta(Action work)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { work(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    private static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found) yield return found;
            foreach (var deeper in All<T>(child)) yield return deeper;
        }
    }

    [Theory]
    [InlineData(1000, 700)]
    [InlineData(1280, 720)]
    [InlineData(1536, 820)]
    [InlineData(1920, 1000)]
    public void ThePageFitsTheWidthAndShowsItsRings(int width, int height) => OnSta(() =>
    {
        var view = new StatisticsView();
        view.Show(Sample(), new DateOnly(2026, 12, 25), DayOfWeek.Monday);
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        foreach (var expander in All<Expander>(view)) expander.IsExpanded = true;
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        var paths = All<System.Windows.Shapes.Path>(view).ToArray();
        Assert.True(paths.Length >= 6 + 24, "rings and the clock should be drawn, found " + paths.Length);
        foreach (var block in All<TextBlock>(view).Where(b => b.IsVisible && b.ActualWidth > 0))
        {
            var right = block.TransformToAncestor(view).Transform(new Point(block.ActualWidth, 0)).X;
            Assert.True(right <= width + 0.5, $"'{block.Text}' ends at {right}, beyond {width}");
        }
        foreach (var path in paths.Where(p => p.IsVisible))
        {
            var right = path.TransformToAncestor(view).Transform(new Point(path.ActualWidth, 0)).X;
            Assert.True(right <= width + 0.5, $"a ring ends at {right}, beyond {width}");
        }
    });

    [Fact]
    public void AWideWindowGivesTheChartsMoreRoomThanANarrowOne() => OnSta(() =>
    {
        double ChartWidth(int width)
        {
            var view = new StatisticsView();
            view.Show(Sample(), new DateOnly(2026, 12, 25), DayOfWeek.Monday);
            // The page takes its width once the first layout has told it the window's.
            for (var pass = 0; pass < 2; pass++) { view.Measure(new Size(width, 900)); view.Arrange(new Rect(0, 0, width, 900)); view.UpdateLayout(); }
            return All<Grid>(view).Where(g => g.Height == 170).Max(g => g.ActualWidth);
        }
        var (wide, narrow) = (ChartWidth(1900), ChartWidth(1000));
        Assert.True(wide > narrow + 400, $"wide {wide}, narrow {narrow}");
    });
}
