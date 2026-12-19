using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>The side bar shows icons only unless <c>Data/rail-wide.marker</c> exists: its own file, so older versions are unaffected.</summary>
public static class RailPreference
{
    private static string Marker(ApplicationPaths paths) => Path.Combine(paths.Data, "rail-wide.marker");

    public static bool IsWide(ApplicationPaths paths) => File.Exists(Marker(paths));

    public static void Set(ApplicationPaths paths, bool wide)
    {
        if (!wide) { File.Delete(Marker(paths)); return; }
        Directory.CreateDirectory(paths.Data);
        File.WriteAllText(Marker(paths), "");
    }
}
