using System.Windows.Controls;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class GeemoLifeTests
{
    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    [Fact]
    public void LivelyMovesHimAndStillLeavesHimAlone() => Sta(() =>
    {
        var lively = new Image();
        GeemoLife.Move(lively, GeemoMood.Party, GeemoMovement.Lively);
        var parts = Assert.IsType<TransformGroup>(lively.RenderTransform).Children;
        Assert.True(parts.OfType<TranslateTransform>().Single().HasAnimatedProperties);
        GeemoLife.Move(lively, GeemoMood.Party, GeemoMovement.Still);
        Assert.All(((TransformGroup)lively.RenderTransform).Children, t => Assert.False(t.HasAnimatedProperties));
        var calm = new Image();
        GeemoLife.Move(calm, GeemoMood.Idle, GeemoMovement.Calm);
        Assert.All(((TransformGroup)calm.RenderTransform).Children, t => Assert.False(t.HasAnimatedProperties));
    });
}
