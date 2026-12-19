using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>
/// Which parts of the app use the plain font instead of the theme's. Its own file (<c>Data/plain-fonts.txt</c>, one area a line),
/// so older versions are unaffected. No file means the theme's font everywhere.
/// </summary>
public static class FontPreference
{
    private static string File_(ApplicationPaths paths) => Path.Combine(paths.Data, "plain-fonts.txt");

    public static IReadOnlySet<FontArea> Plain(ApplicationPaths paths)
    {
        var plain = new HashSet<FontArea>();
        try
        {
            if (File.Exists(File_(paths)))
                foreach (var line in File.ReadAllLines(File_(paths)))
                    if (Enum.TryParse<FontArea>(line, out var area) && Enum.IsDefined(area)) plain.Add(area);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return plain;
    }

    public static void Set(ApplicationPaths paths, FontArea area, bool themeFont)
    {
        var plain = Plain(paths).ToHashSet();
        if (themeFont) plain.Remove(area); else plain.Add(area);
        if (plain.Count == 0) { if (File.Exists(File_(paths))) File.Delete(File_(paths)); return; }
        Directory.CreateDirectory(paths.Data);
        File.WriteAllLines(File_(paths), plain.Order().Select(a => a.ToString()));
    }
}
