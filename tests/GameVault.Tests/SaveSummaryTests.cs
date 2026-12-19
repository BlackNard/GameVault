using GameVault.Core;

namespace GameVault.Tests;

public sealed class SaveSummaryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    private static CompletedBackup Backup(TimeSpan ago) => new("folder", new(1, Guid.NewGuid(), Guid.NewGuid(), Now - ago, "f", [], [], []));

    [Theory]
    [InlineData(BackupPhase.Complete, 3, "Saves backed up 3 h ago", false)]
    [InlineData(BackupPhase.Unchanged, 30, "Saves backed up yesterday", false)]
    [InlineData(BackupPhase.Failed, 3, "Saves need attention", true)]
    [InlineData(BackupPhase.Blocked, 3, "Saves need attention", true)]
    [InlineData(BackupPhase.Working, 3, "Backing up saves…", false)]
    public void SaysWhatMattersInOneLine(BackupPhase phase, int hoursAgo, string text, bool attention) =>
        Assert.Equal((text, attention), SaveSummary.For(new(Guid.NewGuid(), phase, "message", Backup(TimeSpan.FromHours(hoursAgo))), Now));

    [Fact]
    public void AGameWithoutABackupSaysSo() =>
        Assert.Equal(("Saves not backed up yet", false), SaveSummary.For(new(Guid.NewGuid(), BackupPhase.None, ""), Now));
}
