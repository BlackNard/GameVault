using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>How much Geemo moves, in its own file (<c>Data/geemo-movement.txt</c>).</summary>
public static class MovementPreference
{
    private static string Document(ApplicationPaths paths) => Path.Combine(paths.Data, "geemo-movement.txt");

    public static GeemoMovement Load(ApplicationPaths paths)
    {
        try
        {
            if (File.Exists(Document(paths)) && Enum.TryParse<GeemoMovement>(File.ReadAllText(Document(paths)).Trim(), out var value) && Enum.IsDefined(value)) return value;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return GeemoMovement.Lively;
    }

    public static void Save(ApplicationPaths paths, GeemoMovement movement)
    {
        Directory.CreateDirectory(paths.Data);
        File.WriteAllText(Document(paths), movement.ToString());
    }
}
