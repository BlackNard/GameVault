namespace GameVault.Core;

/// <summary>What Geemo says. The words live here so tests can hold them short and plain.</summary>
public static class GeemoLines
{
    public static string Library(string? recentGame) =>
        recentGame is null ? "Pick a game. I'll keep the time." : $"{recentGame} is waiting when you are.";

    public static string Game(string name, bool running) =>
        running ? $"Keeping time for {name}." : $"{name}. Good choice.";
}
