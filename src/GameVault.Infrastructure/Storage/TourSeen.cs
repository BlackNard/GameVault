using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>That Geemo has introduced himself, in its own file (<c>Data/tour-seen.txt</c>).</summary>
public static class TourSeen
{
    private static string Document(ApplicationPaths paths) => Path.Combine(paths.Data, "tour-seen.txt");

    public static bool Read(ApplicationPaths paths) => File.Exists(Document(paths));

    /// <summary>A file that cannot be written only means he introduces himself again next time.</summary>
    public static void Write(ApplicationPaths paths)
    {
        try
        {
            Directory.CreateDirectory(paths.Data);
            File.WriteAllText(Document(paths), "1");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
