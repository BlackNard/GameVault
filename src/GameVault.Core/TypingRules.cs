namespace GameVault.Core;

/// <summary>How fast Geemo's screen types.</summary>
public static class TypingRules
{
    public const int MillisecondsPerLetter = 18;

    public static int Visible(TimeSpan elapsed, int length) =>
        (int)Math.Clamp(elapsed.TotalMilliseconds / MillisecondsPerLetter, 0, length);
}
