using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Tests;

public sealed class RailPreferenceTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "GameVault rail", Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(root, true); } catch (IOException) { } }

    [Fact]
    public void TheSideBarIsSlimUntilWidenedAndRemembersIt()
    {
        Directory.CreateDirectory(root);
        var paths = ApplicationPaths.FromRoot(root);
        Assert.False(RailPreference.IsWide(paths));
        RailPreference.Set(paths, true);
        RailPreference.Set(paths, true);
        Assert.True(RailPreference.IsWide(paths));
        RailPreference.Set(paths, false);
        Assert.False(RailPreference.IsWide(paths));
        Assert.Empty(Directory.GetFiles(paths.Data));
    }
}
