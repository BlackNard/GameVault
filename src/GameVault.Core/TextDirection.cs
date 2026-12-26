namespace GameVault.Core;

/// <summary>
/// Decides which edge a block of writing starts from, by the script most of its letters are in
/// (the same rule TheWriter uses). Text without letters has no direction of its own.
/// </summary>
public static class TextDirection
{
    /// <summary>True for right to left, false for left to right, null when the text has no letters.</summary>
    public static bool? Of(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        int letters = 0, rightToLeft = 0;
        foreach (var c in text)
        {
            if (!char.IsLetter(c)) continue;
            letters++;
            if (IsRightToLeftLetter(c)) rightToLeft++;
        }
        return letters == 0 ? null : rightToLeft * 2 >= letters;
    }

    public static bool IsRightToLeft(string? text) => Of(text) == true;

    private static bool IsRightToLeftLetter(char c) =>
        c is >= '\u0590' and <= '\u08FF' || c is >= '\uFB1D' and <= '\uFDFF' || c is >= '\uFE70' and <= '\uFEFF';
}
