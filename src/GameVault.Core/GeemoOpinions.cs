namespace GameVault.Core;

/// <summary>What Geemo thinks of a part of the Statistics rings. Short and plain, with a cheeky one now and then.</summary>
public static class GeemoOpinions
{
    /// <summary>A steady number for a name, so one game keeps the same opinion every time.</summary>
    public static int Pick(string name) => name.Aggregate(7, (sum, c) => (sum * 31 + c) & 0x7fffffff);

    /// <summary>His opinion of a game, genre or status that takes <paramref name="share"/> (0 to 1) of the time; <paramref name="rank"/> 0 is the largest.</summary>
    public static string OnShare(string name, double share, int rank, int pick = 0) => share switch
    {
        >= 0.8 => (pick % 3) switch { 1 => "Basically the only thing you play.", 2 => "Faithful, aren't you?", _ => "Almost all your time. Commitment!" },
        >= 0.5 => (pick % 3) switch { 1 => "More than half. True love.", 2 => "Half your time, no shame.", _ => "The big favourite, no contest." },
        >= 0.25 => (pick % 3) switch { 1 => "A big slice of your time.", 2 => rank == 0 ? "Top spot, well earned." : "Solid, loyal hours.", _ => "You keep coming back to this." },
        >= 0.1 => (pick % 3) switch { 1 => "A fair chunk, nicely played.", 2 => "Not the main, but a regular.", _ => "A solid slice." },
        >= 0.02 => (pick % 3) switch { 1 => "A small slice, but it counts.", 2 => "A visit now and then.", _ => "Just a taste." },
        _ => (pick % 3) switch { 1 => "Barely a snack. I'm counting it.", 2 => "A quick look, I see.", _ => "A tiny slice. Still counts." }
    };

    /// <summary>His opinion of an hour of the day on the 24 hour ring.</summary>
    public static string OnHour(int hour, long seconds, bool busiest)
    {
        if (seconds <= 0) return hour is >= 0 and < 6 ? "Asleep, I hope." : "A quiet hour. I rested.";
        if (busiest) return "Your favourite hour. Prime time!";
        return hour switch
        {
            < 6 => "Late night? Respect.",
            < 12 => "Morning gaming. Nice.",
            < 18 => "An afternoon session.",
            _ => "Evening play. Classic."
        };
    }
}
