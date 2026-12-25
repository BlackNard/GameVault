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
    public void ARingShowsTheTotalUntilASliceIsHoveredThenThatSlicesFigures() => OnSta(() =>
    {
        var ring = RingChart.Build([new("Blender", 60, "1h 00m"), new("Dogma", 40, "40m")], "1h 40m", "played", 160);
        ring.Measure(new Size(800, 400));
        var words = RingChart.Text(ring);
        Assert.Contains("1h 40m", words);
        Assert.DoesNotContain("Blender", words); // no standing list beside the ring
        var slices = RingChart.Slices(ring);
        Assert.Equal(2, slices.Length);
        Hover(slices[0], System.Windows.Input.Mouse.MouseEnterEvent);
        words = RingChart.Text(ring);
        Assert.Contains("Blender", words);
        Assert.Contains("1h 00m", words);
        Assert.Contains("60%", words);
        Assert.Equal(1, slices[0].Opacity, 6);
        Assert.True(slices[1].Opacity < 0.5, "the other slices step back");
        Assert.True(slices[0].RenderTransform.Value.M11 > 1, "the hovered slice grows");
        Hover(slices[0], System.Windows.Input.Mouse.MouseLeaveEvent);
        Assert.DoesNotContain("Blender", RingChart.Text(ring));
        Assert.Contains("1h 40m", RingChart.Text(ring));
        Assert.True(slices[1].Opacity > 0.9);
        Assert.Contains("Blender: 1h 00m", System.Windows.Automation.AutomationProperties.GetName(ring));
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
        Assert.Contains("09:00", RingChart.Text(clock));
        Assert.Contains("15m", RingChart.Text(clock));
        Hover(hours24[9], System.Windows.Input.Mouse.MouseLeaveEvent);
        Assert.Contains("Busiest", RingChart.Text(clock));
    });
}
