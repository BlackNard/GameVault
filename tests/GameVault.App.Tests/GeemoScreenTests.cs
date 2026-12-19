using System.Windows;
using System.Windows.Automation;

namespace GameVault.App.Tests;

public sealed class GeemoScreenTests
{
    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    [Fact]
    public void WithoutMotionTheWholeLineShowsAtOnce() => Sta(() =>
    {
        var screen = new GeemoScreen { Animate = () => false };
        screen.Say("Frostpunk. Good choice.");
        Assert.Equal("Frostpunk. Good choice.", screen.Shown);
    });

    [Fact]
    public void TypingStartsEmptyAndAClickShowsItAll() => Sta(() =>
    {
        var screen = new GeemoScreen { Animate = () => true };
        screen.Say("Keeping time for Frostpunk.");
        Assert.Equal("", screen.Shown);
        screen.ShowAll();
        Assert.Equal("Keeping time for Frostpunk.", screen.Shown);
    });

    [Fact]
    public void ANewLineReplacesTheOneBeingTyped() => Sta(() =>
    {
        var screen = new GeemoScreen { Animate = () => true };
        screen.Say("First line."); screen.Say("Second line."); screen.ShowAll();
        Assert.Equal("Second line.", screen.Shown);
        screen.Say("Second line.");
        Assert.Equal("Second line.", screen.Shown);   // the same line is not typed again
    });

    [Fact]
    public void AScreenReaderGetsTheWholeLine() => Sta(() =>
    {
        var screen = new GeemoScreen { Animate = () => true };
        screen.Say("Pick a game. I'll keep the time.");
        Assert.Equal("Pick a game. I'll keep the time.", AutomationProperties.GetName(screen));
    });
}
