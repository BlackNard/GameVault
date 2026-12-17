using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using GameVault.Core;

namespace GameVault.App.Tests;

/// <summary>The recap slides (issue #117): paging, the last slide's button, and where the recap can be opened from. No window is shown.</summary>
public sealed class RecapViewTests
{
    private static string Source(string file, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App", file));

    private static RecapSlide[] Slides() =>
    [
        new(RecapKind.Title, "Your 2026 in games", "2026", "Use the arrow keys or the buttons to go through it.", []),
        new(RecapKind.Time, "Time played", "7 h 10 min", "across 5 days and 3 games · 5 sessions", []),
        new(RecapKind.TopGames, "Your top games", "", "", [new("A", 1, "6 h"), new("B", 0.2, "1 h"), new("C", 0, "")]),
        new(RecapKind.Closing, "That was 2026", "Thanks for playing", "Made on this PC from the play GameVault recorded.", [])
    ];

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { failure = e; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static T Find<T>(DependencyObject root, Func<T, bool> match) where T : DependencyObject
    {
        var found = new HashSet<T>();
        var visited = new HashSet<DependencyObject>();
        void Walk(DependencyObject node)
        {
            if (!visited.Add(node)) return;
            if (node is T item && match(item)) found.Add(item);
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) Walk(child);
            if (node is ContentControl { Content: DependencyObject content }) Walk(content);
            if (node is Border { Child: { } child2 }) Walk(child2);
        }
        Walk(root);
        return found.Single();
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [Fact]
    public void ThePagesCanBeSteppedThroughAndTheLastButtonSaysDone() => OnSta(() =>
    {
        var view = new RecapView("Midnight", Slides(), _ => null);
        view.Measure(new Size(1100, 760)); view.Arrange(new Rect(0, 0, 1100, 760)); view.UpdateLayout();
        var back = Find<Button>(view, b => (b.Content as string) == "Back");
        var next = Find<Button>(view, b => (b.Content as string) == "Next");
        Assert.Equal(0, view.Index);
        Assert.False(back.IsEnabled);
        Click(next); Click(next);
        Assert.Equal(2, view.Index);
        Assert.True(back.IsEnabled);
        Click(back);
        Assert.Equal(1, view.Index);
        Click(next); Click(next);
        Assert.Equal(3, view.Index);
        Assert.Equal("Done", next.Content);
        var completed = 0;
        view.Completed += (_, _) => completed++;
        Click(next);
        Assert.Equal(1, completed);
        Assert.Equal(3, view.Index);
    });

    [Fact]
    public void EverySlideBuildsWithItsWordsAndBars() => OnSta(() =>
    {
        var view = new RecapView("Midnight", Slides(), _ => null);
        var next = Find<Button>(view, b => (b.Content as string) == "Next");
        var texts = new List<string>();
        for (var i = 0; i < view.Count; i++)
        {
            view.Measure(new Size(1100, 760)); view.Arrange(new Rect(0, 0, 1100, 760)); view.UpdateLayout();
            var found = new List<string>();
            var seen = new HashSet<DependencyObject>();
            void Collect(DependencyObject node)
            {
                if (!seen.Add(node)) return;
                if (node is TextBlock { Text.Length: > 0 } block) found.Add(block.Text);
                foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) Collect(child);
                if (node is ContentControl { Content: DependencyObject content }) Collect(content);
                if (node is Border { Child: { } child2 }) Collect(child2);
            }
            Collect(view);
            texts.AddRange(found);
            if (i < view.Count - 1) Click((Button)(Find<Button>(view, b => (b.Content as string) is "Next" or "Done")));
        }
        Assert.Contains("Your 2026 in games", texts);
        Assert.Contains("7 h 10 min", texts);
        Assert.Contains("6 h", texts);
        Assert.Contains("Thanks for playing", texts);
        Assert.NotNull(next);
    });

    [Fact]
    public void ASlideWithoutAnImageForItsGameStillBuilds() => OnSta(() =>
    {
        var game = Guid.NewGuid();
        var view = new RecapView("Midnight", [new(RecapKind.TopGame, "Your most played game", "A", "6 h · 3 sessions", [], game)], id => id == game ? Path.Combine(Path.GetTempPath(), "does-not-exist.png") : null);
        view.Measure(new Size(1100, 760)); view.Arrange(new Rect(0, 0, 1100, 760)); view.UpdateLayout();
        Assert.Equal(1, view.Count);
    });

    [Fact]
    public void TheRecapOpensFromStatisticsThePaletteAndANoticeAndIsAskedForOnlyOnce()
    {
        var recap = Source("MainWindow.Recap.cs");
        Assert.Contains("YearRecap.Slides(", recap);
        Assert.Contains("RecapSeen.Write(", recap);
        Assert.Contains("NoticeKind.Recap", recap);
        Assert.Contains("today.Month is not (12 or 1)", recap);                      // the history is only read in the months it is announced
        Assert.Contains("_ = CheckRecapNoticeAsync();", Source("MainWindow.xaml.cs"));
        Assert.Contains("RecapRequested += async (_, year) => await ShowRecapAsync(year);", Source("MainWindow.Statistics.cs"));
        Assert.Contains("\"Open your year recap\"", Source("MainWindow.Shell.cs"));
        Assert.Contains("RecapSeen.Write(paths.Root, recapYear)", Source("MainWindow.Notices.cs"));          // dismissing it counts as seen
        Assert.Contains("RecapView editor=>editor.CanLeaveAsync", Source("MainWindow.Navigation.cs"));
        var view = Source("RecapView.cs");
        foreach (var key in new[] { "Key.Escape", "Key.Left", "Key.Right", "Key.Home", "Key.End" }) Assert.Contains(key, view);
        Assert.Contains("Motion.Play(stage, MotionKind.Page)", view);                // so Reduce motion turns it off
    }
}
