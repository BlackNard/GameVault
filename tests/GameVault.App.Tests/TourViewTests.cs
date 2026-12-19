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
