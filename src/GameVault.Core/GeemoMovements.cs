namespace GameVault.Core;

/// <summary>How much Geemo moves: the player's choice. Lively until changed.</summary>
public enum GeemoMovement { Lively, Calm, Still }

/// <summary>Small things he does now and then on top of his steady movement.</summary>
public enum GeemoAntic { Blink, Hop, Tilt, Wiggle, Wink, Wave }

/// <summary>His steady movement: how far up, how far to each side (degrees), how much he breathes, and how long one swing takes.</summary>
public sealed record GeemoLoop(double Bob, double Sway, double Breathe, int Milliseconds);

public static class GeemoMovements
{
    public static GeemoMovement Level(GeemoMovement chosen, bool reduceMotion, bool windowsAnimations) =>
        MotionRules.Enabled(reduceMotion, windowsAnimations) ? chosen : GeemoMovement.Still;

    public static GeemoLoop Loop(GeemoMood mood) => mood switch
    {
        GeemoMood.Hello => new(5, 7, 0.02, 700),
        GeemoMood.Cheeky => new(3, 8, 0.02, 1100),
        GeemoMood.Playing => new(6, 4, 0.03, 500),
        GeemoMood.Working => new(2, 6, 0, 450),
        GeemoMood.Problem => new(0, 5, 0.01, 900),
        GeemoMood.Resting => new(0, 0, 0.06, 2600),
        GeemoMood.Party => new(10, 10, 0.05, 550),
        _ => new(4, 4, 0.02, 1400),
    };

    /// <summary>The antic for this turn, or nothing. <paramref name="pick"/> is any number; the caller draws it at random.</summary>
    public static GeemoAntic? Antic(GeemoMood mood, GeemoMovement level, int pick)
    {
        if (level == GeemoMovement.Still) return null;
        var blinks = GeemoMoods.Blinks(mood);
        if (level == GeemoMovement.Calm) return blinks ? GeemoAntic.Blink : null;
        var can = new List<GeemoAntic> { GeemoAntic.Hop, GeemoAntic.Tilt, GeemoAntic.Wiggle };
        if (mood == GeemoMood.Resting) can = [GeemoAntic.Tilt];
        if (blinks) can.Add(GeemoAntic.Blink);
        if (mood is GeemoMood.Idle or GeemoMood.Cheeky) can.AddRange([GeemoAntic.Wink, GeemoAntic.Wave]);
        return can[Math.Abs(pick % can.Count)];
    }
}
