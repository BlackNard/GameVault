using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Tests;

public sealed class PixelFontPreferenceTests
{
    [Fact]
    public void OnByDefaultAndStaysOffOnceTurnedOff()
    {
        var root = Path.Combine(Path.GetTempPath(), "gv-pixel-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            var paths = ApplicationPaths.FromRoot(root);
            Assert.True(PixelFontPreference.IsOn(paths));
            PixelFontPreference.Set(paths, false);
            Assert.False(PixelFontPreference.IsOn(ApplicationPaths.FromRoot(root)));
            PixelFontPreference.Set(paths, true);
            Assert.True(PixelFontPreference.IsOn(paths));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
