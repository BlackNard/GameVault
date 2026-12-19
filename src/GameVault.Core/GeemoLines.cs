namespace GameVault.Core;

/// <summary>What Geemo says. The words live here so tests can hold them short and plain.</summary>
public static class GeemoLines
{
    // Pick 0 to 2 is plain, 3 is the cheeky one. The caller keeps one pick, so a line on screen does not keep changing.
    public static string Library(string? recentGame, int pick = 0) => recentGame is null
        ? (pick % 4) switch { 1 => "Your shelf, your rules. Pick one.", 3 => "So many games, so little evening.", _ => "Pick a game. I'll keep the time." }
        : (pick % 4) switch { 1 => $"Back to {recentGame}?", 3 => $"{recentGame} misses you. Just saying.", _ => $"{recentGame} is waiting when you are." };

    public static string Game(string name, bool running, int pick = 0) => running
        ? $"Keeping time for {name}."
        : (pick % 4) switch { 1 => $"{name} is ready when you are.", 3 => $"{name} again? Great taste.", _ => $"{name}. Good choice." };
}
