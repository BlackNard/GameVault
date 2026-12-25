using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class TourViewTests
{
    [Fact]
    public void HeShowsTheStopsRepliesAndReportsTheOnePressed()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var view = new TourView { Moving = () => false };
                TourReply? heard = null;
                var skipped = false;
                view.Replied += r => heard = r;
                view.Skipped += () => skipped = true;
                var stop = GeemoTour.Script(updating: false)[0];
                view.Measure(new Size(1200, 800));
                view.Arrange(new Rect(0, 0, 1200, 800));
                view.Show(stop, new Rect(10, 100, 60, 40));
                Assert.Equal(stop.Replies.Select(r => r.Text), view.Replies.Select(b => (string)b.Content));
                Assert.Equal(stop.Line, view.Said);
                view.Replies.Last().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(stop.Replies[^1], heard);
                view.SkipButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.True(skipped);
                view.Show(GeemoTour.Script(false)[^1], null);
                Assert.Equal(2, view.Replies.Count());
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }
}

/// <summary>Small and ordinary screens, such as a 24 inch 1080p monitor at 125% (1536 by 864 units, less the title bar), show the whole tour.</summary>
public sealed class TourFitsScreensTests
{
    [Theory]
    [InlineData(1280, 676)]
    [InlineData(1366, 724)]
    [InlineData(1536, 820)]
    [InlineData(1920, 1036)]
    [InlineData(900, 576)]
    public void EverythingTheTourDrawsStaysInsideTheWindow(int width, int height)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var view = new TourView { Moving = () => false };
                view.Measure(new Size(width, height));
                view.Arrange(new Rect(0, 0, width, height));
                var places = new Rect?[] { null, new(10, 100, 60, 40), new(width - 80, 60, 60, 40), new(width / 2.0, height - 60, 80, 40), new(width - 200, height - 70, 160, 40) };
                foreach (var stop in GeemoTour.Script(updating: true).Concat(GeemoTour.Script(updating: false)))
                    foreach (var place in places)
                    {
                        view.Show(stop, place);
                        view.UpdateLayout();
                        foreach (UIElement child in view.Children)
                        {
                            if (child.Visibility != Visibility.Visible || child is System.Windows.Shapes.Shape) continue;
                            var box = new Rect(Canvas.GetLeft(child), Canvas.GetTop(child), child.RenderSize.Width, child.RenderSize.Height);
                            if (double.IsNaN(box.X) || double.IsNaN(box.Y) || box.Width == 0) continue;
                            Assert.True(box.Left >= -0.5 && box.Top >= -0.5 && box.Right <= width + 0.5 && box.Bottom <= height + 0.5,
                                $"{child.GetType().Name} at {box} is outside {width}x{height} (stop '{stop.Line}')");
                        }
                    }
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }
}
