namespace GameVault.Core;

public sealed record MoodContext(bool Recap = false, bool Running = false, bool Problem = false, bool Working = false, bool Greeting = false,
    bool Cheeky = false, TimeSpan? SinceLastPlayed = null);

public static class GeemoMoods
{
    public static readonly TimeSpan RestsAfter = TimeSpan.FromDays(7);

    /// <summary>One mood at a time: what is happening now before how things have been.</summary>
    public static GeemoMood For(MoodContext c) =>
        c.Recap ? GeemoMood.Party
        : c.Running ? GeemoMood.Playing
        : c.Problem ? GeemoMood.Problem
        : c.Working ? GeemoMood.Working
        : c.Greeting ? GeemoMood.Hello
        : c.SinceLastPlayed >= RestsAfter ? GeemoMood.Resting
        : c.Cheeky ? GeemoMood.Cheeky
        : GeemoMood.Idle;

    /// <summary>Moods whose eyes are open cursors; the others are already shut, curved or busy.</summary>
    public static bool Blinks(GeemoMood mood) => mood is GeemoMood.Idle or GeemoMood.Hello or GeemoMood.Cheeky or GeemoMood.Problem;
}
