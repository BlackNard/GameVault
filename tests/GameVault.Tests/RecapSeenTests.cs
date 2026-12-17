using GameVault.Infrastructure.Library;

namespace GameVault.Tests;

public sealed class RecapSeenTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "GameVault recap seen", Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(root, true); } catch (IOException) { } }

    [Fact]
    public void NothingIsSeenAtFirstAndTheHighestYearIsKept()
    {
        Assert.Null(RecapSeen.Read(root));
        RecapSeen.Write(root, 2026);
        Assert.Equal(2026, RecapSeen.Read(root));
        RecapSeen.Write(root, 2025);                                  // opening an older recap does not bring the notice back
        Assert.Equal(2026, RecapSeen.Read(root));
        RecapSeen.Write(root, 2027);
        Assert.Equal(2027, RecapSeen.Read(root));
        Assert.True(File.Exists(Path.Combine(root, "Cache", "recap-seen.txt")));
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("-5")]
    [InlineData("12")]
    [InlineData("99999")]
    [InlineData("")]
    public void AnOddFileMeansNothingSeen(string content)
    {
        Directory.CreateDirectory(Path.Combine(root, "Cache"));
        File.WriteAllText(Path.Combine(root, "Cache", "recap-seen.txt"), content);
        Assert.Null(RecapSeen.Read(root));
    }

    [Fact]
    public void AHugeFileIsIgnored()
    {
        Directory.CreateDirectory(Path.Combine(root, "Cache"));
        File.WriteAllText(Path.Combine(root, "Cache", "recap-seen.txt"), new string('1', 100));
        Assert.Null(RecapSeen.Read(root));
    }
}
