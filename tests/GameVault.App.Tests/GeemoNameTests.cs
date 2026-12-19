using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace GameVault.App.Tests;

public sealed class GeemoNameTests
{
    private static string Here([CallerFilePath] string here = "") => here;

    /// <summary>The owner's rule: the old name is never said to a player. Identifiers, paths and names existing installs rely on are not words.</summary>
    [Fact]
    public void NothingAPlayerReadsSaysTheOldName()
    {
        var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "src"));
        var word = new Regex(@"(?<![\w./\\\-])GameVault(?![\w;/\\\-|]|\.\w)");
        var said = new Regex("\"(?:\\\\.|[^\"\\\\\\n])*\"|>[^<\\n]+<");
        var found = Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs") || f.EndsWith(".xaml")) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(f => File.ReadLines(f).Where(l => !l.TrimStart().StartsWith("//")).SelectMany(l => said.Matches(l).Select(m => m.Value))
                .Where(text => word.IsMatch(text)).Select(text => Path.GetFileName(f) + ": " + text))
            // the one exception: the folder name save finding must go on ignoring
            .Where(line => line != "SaveFinding.cs: \"GameVault\"")
            .ToArray();
        Assert.Empty(found);
    }
}
