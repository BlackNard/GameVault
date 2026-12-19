namespace GameVault.Core;

/// <summary>One Geemo per view: of the pictures on show, only the highest ranked one is seen.</summary>
public static class GeemoStage
{
    public const int SideBar = 0, PageHeader = 1, PageMiddle = 2, Tip = 3, Overlay = 4;

    public static int Winner(IReadOnlyList<(int Rank, bool Shown)> pictures)
    {
        var winner = -1;
        for (var i = 0; i < pictures.Count; i++)
            if (pictures[i].Shown && (winner < 0 || pictures[i].Rank > pictures[winner].Rank)) winner = i;
        return winner;
    }
}
