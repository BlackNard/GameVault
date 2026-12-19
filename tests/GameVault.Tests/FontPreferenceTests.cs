using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Tests;

public sealed class FontPreferenceTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "GameVault fonts", Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(root, true); } catch (IOException) { } }

    [Fact]
    public void EveryPartUsesTheThemeFontUntilTurnedOffAndItIsRemembered()
    {
        Directory.CreateDirectory(root);
        var paths = ApplicationPaths.FromRoot(root);
        Assert.Empty(FontPreference.Plain(paths));
        FontPreference.Set(paths, FontArea.Text, false);
        FontPreference.Set(paths, FontArea.Geemo, false);
        Assert.Equal([FontArea.Text, FontArea.Geemo], FontPreference.Plain(ApplicationPaths.FromRoot(root)).Order());
        FontPreference.Set(paths, FontArea.Text, true);
        FontPreference.Set(paths, FontArea.Geemo, true);
        Assert.Empty(FontPreference.Plain(paths));
        Assert.Empty(Directory.GetFiles(paths.Data));
    }
}
