using System.Windows;
using System.Windows.Controls;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class RingChartTests
{
    private static void OnSta(Action work)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { work(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void SlicesShareTheCircleInProportionAndStartAtTheTop()
    {
        var angles = RingChart.Angles([50, 25, 25], gap: 0);
        Assert.Equal([(0.0, 180.0), (180.0, 90.0), (270.0, 90.0)], angles);
        var gapped = RingChart.Angles([1, 1], gap: 2);
        Assert.Equal(178, gapped[0].Sweep, 6);
        Assert.Equal(1, gapped[0].Start, 6);
    }

    [Fact]
    public void ASingleSliceIsAWholeRingAndNothingPlayedHasNoSlices()
    {
        Assert.Equal([(0.0, 360.0)], RingChart.Angles([7], gap: 3));
        Assert.Empty(RingChart.Angles([0, 0], gap: 1));
        Assert.Equal([(0.0, 360.0)], RingChart.Angles([0, 5, 0], gap: 1));
    }

    private static void Hover(UIElement element, RoutedEvent kind) =>
        element.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0) { RoutedEvent = kind });

    [Fact]
    public void ARingKeepsItsTotalAndListAndOpensGeemosCardOnHover() => OnSta(() =>
    {
        var ring = RingChart.Build([new("Blender", 60, "1h 00m"), new("Dogma", 40, "40m")], "1h 40m", "played", 160);
        ring.Measure(new Size(800, 400));
        var words = RingChart.Text(ring);
        Assert.Contains("1h 40m", words);
        Assert.Contains("Blender", words);   // the list stays beside the ring
        Assert.Contains("60%", words);
        Assert.False(RingChart.CardOf(ring).Open);
        var slices = RingChart.Slices(ring);
        Assert.Equal(2, slices.Length);
        Hover(slices[0], System.Windows.Input.Mouse.MouseEnterEvent);
        var (open, card) = RingChart.CardOf(ring);
        Assert.True(open);
        Assert.Contains("Blender · 1h 00m · 60%", card);
        Assert.Contains(GeemoOpinions.OnShare("Blender", 0.6, 0, GeemoOpinions.Pick("Blender")), card);
        Assert.Contains("1h 40m", RingChart.Text(ring)); // the middle does not change
        Assert.Equal(1, slices[0].Opacity, 6);
        Assert.True(slices[1].Opacity < 0.5, "the other slices step back");
        Assert.True(slices[0].RenderTransform.Value.M11 > 1, "the hovered slice grows");
        Hover(slices[0], System.Windows.Input.Mouse.MouseLeaveEvent);
        Assert.False(RingChart.CardOf(ring).Open);
        Assert.True(slices[1].Opacity > 0.9);
        Assert.Contains("Blender: 1h 00m", System.Windows.Automation.AutomationProperties.GetName(ring));
    });

    [Fact]
    public void HoveringAGameInTheListLightsItsSliceAndOpensTheSameCard() => OnSta(() =>
    {
        var ring = RingChart.Build([new("Blender", 60, "1h 00m"), new("Dogma", 40, "40m")], "1h 40m", "played", 160);
        var row = LogicalTreeHelper.GetChildren(((StackPanel)ring).Children.OfType<StackPanel>().Single()).OfType<DockPanel>().ElementAt(1);
        Hover(row, System.Windows.Input.Mouse.MouseEnterEvent);
        Assert.Contains("Dogma · 40m · 40%", RingChart.CardOf(ring).Words);
        Assert.True(RingChart.Slices(ring)[0].Opacity < 0.5);
        Hover(row, System.Windows.Input.Mouse.MouseLeaveEvent);
        Assert.False(RingChart.CardOf(ring).Open);
    });

    [Fact]
    public void TheClockRingHas24HoursAndShadesTheBusiestMost() => OnSta(() =>
    {
        var hours = new long[24];
        hours[21] = 3600; hours[9] = 900;
        var clock = RingChart.Clock(hours, 150);
        clock.Measure(new Size(400, 400));
        Assert.Contains("21:00", System.Windows.Automation.AutomationProperties.GetName(clock));
        Assert.Contains("Busiest", RingChart.Text(clock));
        var hours24 = RingChart.Slices(clock);
        Assert.Equal(24, hours24.Length);
        Hover(hours24[9], System.Windows.Input.Mouse.MouseEnterEvent);
        var (open, card) = RingChart.CardOf(clock);
        Assert.True(open);
        Assert.Contains("09:00 to 10:00 · 15m", card);
        Assert.Contains(GeemoOpinions.OnHour(9, 900, false), card);
        Hover(hours24[9], System.Windows.Input.Mouse.MouseLeaveEvent);
        Assert.False(RingChart.CardOf(clock).Open);
        Assert.Contains("Busiest", RingChart.Text(clock));
    });
}
