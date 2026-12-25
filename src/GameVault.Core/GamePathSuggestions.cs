namespace GameVault.Core;

public static class GamePathSuggestions
{
    public static string WorkingDirectory(string previousExecutable, string currentWorkingDirectory, string selectedExecutable)
    {
        var previousParent = Parent(previousExecutable);
        return string.IsNullOrWhiteSpace(currentWorkingDirectory) ||
            string.Equals(currentWorkingDirectory.Trim().TrimEnd(Path.DirectorySeparatorChar), previousParent, StringComparison.OrdinalIgnoreCase)
            ? Parent(selectedExecutable) : currentWorkingDirectory;
    }

    public static string GameName(string currentName, string selectedExecutable)
    {
        if (!string.IsNullOrWhiteSpace(currentName)) return currentName;
        var executable = selectedExecutable.Trim().Trim('"');
        // Many games keep the program in a build folder (BioShock Infinite: Binaries\Win32): the game's own folder is the one above those.
        var folder = Parent(executable);
        while (folder.Length > 0 && BuildFolders.Contains(Path.GetFileName(folder.TrimEnd('\\', '/')))) folder = Parent(folder);
        var folderName = Path.GetFileName(folder.TrimEnd('\\', '/'));
        return !string.IsNullOrWhiteSpace(folderName) ? folderName : Words(Path.GetFileNameWithoutExtension(executable));
    }

    /// <summary>Folders that hold a build of a game, not the game itself.</summary>
    private static readonly HashSet<string> BuildFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "bin32", "bin64", "binaries", "win32", "win64", "win", "x64", "x86", "x32", "release", "shipping", "retail", "windows", "windowsnoeditor", "windowsclient"
    };

    /// <summary>A program name written as words: "BioShockInfinite" becomes "Bio Shock Infinite".</summary>
    private static string Words(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"(?<=\p{Ll})(?=\p{Lu})", " ");

    private static string Parent(string path)
    {
        try { return Path.GetDirectoryName(path.Trim().Trim('"')) ?? ""; }
        catch (ArgumentException) { return ""; }
    }
}
