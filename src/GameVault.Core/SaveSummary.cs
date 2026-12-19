namespace GameVault.Core;

/// <summary>One short line about a game's save backups, for the library banner.</summary>
public static class SaveSummary
{
    public static (string Text, bool NeedsAttention) For(BackupResult result, DateTimeOffset now) => result.Phase switch
    {
        BackupPhase.Working => ("Backing up saves…", false),
        BackupPhase.Blocked or BackupPhase.Failed => ("Saves need attention", true),
        _ when result.LastSuccess is { } last => ("Saves backed up " + LowerFirst(ContinuePlaying.Ago(last.Manifest.CreatedAt, now)), false),
        _ => ("Saves not backed up yet", false)
    };

    private static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text[1..];
}
