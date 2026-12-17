using System.Globalization;
using System.Text;

namespace GameVault.Infrastructure.Library;

/// <summary>The newest year whose recap the player has opened or dismissed (Cache/recap-seen.txt), so its notice comes once. Never throws.</summary>
public static class RecapSeen
{
    private static string PathFor(string root) => Path.Combine(root, "Cache", "recap-seen.txt");

    public static int? Read(string root)
    {
        try
        {
            var file = new FileInfo(PathFor(root));
            return file.Exists && file.Length <= 20 && int.TryParse(File.ReadAllText(file.FullName, Encoding.UTF8).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year is >= 1970 and <= 9999 ? year : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Keeps the highest year, so opening an older recap does not bring a newer notice back.</summary>
    public static void Write(string root, int year)
    {
        if (Read(root) is { } seen && seen >= year) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathFor(root))!);
            File.WriteAllText(PathFor(root), year.ToString(CultureInfo.InvariantCulture), new UTF8Encoding(false));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
