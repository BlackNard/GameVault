using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Tests;

public sealed class GeemoMovementTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "GameVault movement", Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(root, true); } catch (IOException) { } }

    [Fact]
    public void ReduceMotionAndWindowsAlwaysWin()
    {
        foreach (var chosen in Enum.GetValues<GeemoMovement>())
        {
            Assert.Equal(chosen, GeemoMovements.Level(chosen, reduceMotion: false, windowsAnimations: true));
            Assert.Equal(GeemoMovement.Still, GeemoMovements.Level(chosen, true, true));
            Assert.Equal(GeemoMovement.Still, GeemoMovements.Level(chosen, false, false));
        }
    }

    [Fact]
    public void EveryMoodMovesInItsOwnWay()
    {
        var moves = Enum.GetValues<GeemoMood>().Select(GeemoMovements.Loop).ToList();
        Assert.All(moves, m => { Assert.True(m.Bob > 0 || m.Sway > 0 || m.Breathe > 0); Assert.InRange(m.Milliseconds, 300, 3000); Assert.InRange(m.Bob, 0, 12); Assert.InRange(m.Sway, 0, 12); });
        Assert.Equal(moves.Count, moves.Distinct().Count());
    }

    [Fact]
    public void AnticsSuitTheMood()
    {
        foreach (var mood in Enum.GetValues<GeemoMood>())
        {
            var seen = Enumerable.Range(0, 60).Select(i => GeemoMovements.Antic(mood, GeemoMovement.Lively, i)).ToHashSet();
            if (!GeemoMoods.Blinks(mood)) Assert.DoesNotContain(GeemoAntic.Blink, seen);
            if (mood is not (GeemoMood.Idle or GeemoMood.Cheeky)) { Assert.DoesNotContain(GeemoAntic.Wink, seen); Assert.DoesNotContain(GeemoAntic.Wave, seen); }
            if (mood == GeemoMood.Idle) Assert.Equal(6, seen.Count);
            var calm = Enumerable.Range(0, 20).Select(i => GeemoMovements.Antic(mood, GeemoMovement.Calm, i)).ToHashSet();
            Assert.All(calm, a => Assert.True(a is null or GeemoAntic.Blink));
            Assert.Null(GeemoMovements.Antic(mood, GeemoMovement.Still, 1));
        }
    }

    [Fact]
    public void LivelyUntilChangedAndTheChoiceIsRemembered()
    {
        Directory.CreateDirectory(root);
        var paths = ApplicationPaths.FromRoot(root);
        Assert.Equal(GeemoMovement.Lively, MovementPreference.Load(paths));
        MovementPreference.Save(paths, GeemoMovement.Calm);
        Assert.Equal(GeemoMovement.Calm, MovementPreference.Load(ApplicationPaths.FromRoot(root)));
    }
}
