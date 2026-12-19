using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>Titles and Geemo use pixel letters unless <c>Data/pixel-font-off.marker</c> exists: its own file, so older versions are unaffected.</summary>
public static class PixelFontPreference
{
    private static string Marker(ApplicationPaths paths) => Path.Combine(paths.Data, "pixel-font-off.marker");

    public static bool IsOn(ApplicationPaths paths) => !File.Exists(Marker(paths));

    public static void Set(ApplicationPaths paths, bool on)
    {
        if (on) { if (File.Exists(Marker(paths))) File.Delete(Marker(paths)); return; }
        Directory.CreateDirectory(paths.Data);
        File.WriteAllText(Marker(paths), "");
    }
}
