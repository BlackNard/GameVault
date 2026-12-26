namespace GameVault.Core;

/// <summary>Decides which edge a written text starts from: the first letter that has a direction wins.</summary>
public static class TextDirection
{
    public static bool IsRightToLeft(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (var c in text)
        {
            if (IsRightToLeftLetter(c)) return true;
            if (char.IsLetter(c)) return false;
        }
        return false;
    }

    private static bool IsRightToLeftLetter(char c) =>
        c is >= '\u0590' and <= '\u08FF' || c is >= '\uFB1D' and <= '\uFDFF' || c is >= '\uFE70' and <= '\uFEFF';
}
