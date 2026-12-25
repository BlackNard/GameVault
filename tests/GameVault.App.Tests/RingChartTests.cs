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

    [Fact]
    public void ARingNamesEverySliceInItsLegendAndForScreenReaders() => OnSta(() =>
    {
        var ring = RingChart.Build([new("Blender", 60, "1h 00m"), new("Dogma", 40, "40m")], "1h 40m", "played", 160);
        ring.Measure(new Size(800, 400));
        Assert.Contains("Blender", RingChart.Text(ring));
        Assert.Contains("60%", RingChart.Text(ring));
        Assert.Contains("1h 40m", RingChart.Text(ring));
        Assert.Contains("Blender: 1h 00m", System.Windows.Automation.AutomationProperties.GetName(ring));
        Assert.True(ring.DesiredSize.Width < 700);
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
        Assert.Equal(24, RingChart.Segments(clock));
    });
}
