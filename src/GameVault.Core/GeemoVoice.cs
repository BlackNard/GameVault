namespace GameVault.Core;

/// <summary>Moments where nothing is at stake. Problems, warnings and confirmations keep their plain wording.</summary>
public enum GeemoMoment { LookingUp, InfoAdded, SavesFound, DataBackedUp, DiagnosticsSaved, DescriptionSaved, PathCopied, NoCaptures, ThemeSaved, LaunchSettingsSaved }

/// <summary>
/// Geemo's lines: mostly a cheerful buddy, one time in four a cheeky one, and never the same joke twice running.
/// The fact comes first in every line. "{0}" is the game's name.
/// </summary>
public sealed class GeemoVoice(int seed)
{
    private static readonly Dictionary<GeemoMoment, (string[] Plain, string[] Cheeky)> Lines = new()
    {
        [GeemoMoment.LookingUp] = (["I'm looking up game information", "Let me look that up"], ["I'm on the case. Magnifier out", "Looking it up. I read fast"]),
        [GeemoMoment.InfoAdded] = (["I added the details for {0}", "{0} has its details now"], ["{0}: dressed up and ready", "I did my homework on {0}"]),
        [GeemoMoment.SavesFound] = (["I found your {0} saves", "Your {0} saves are sorted"], ["Found the {0} saves. Nothing hides from me", "{0} saves: tracked down"]),
        [GeemoMoment.DataBackedUp] = (["I backed up your GameVault data", "Your library is backed up"], ["Backup done. Sleep well", "All packed and labelled"]),
        [GeemoMoment.DiagnosticsSaved] = (["I saved the diagnostics package", "The diagnostics package is ready"], ["My medical file is ready", "Diagnostics packed. Say ahh"]),
        [GeemoMoment.DescriptionSaved] = (["I saved your description", "Your description is saved"], ["Saved. Nice words, author", "Got it, word for word"]),
        [GeemoMoment.PathCopied] = (["I copied the path", "The path is copied"], ["Copied. Paste away", "Path in your pocket"]),
        [GeemoMoment.NoCaptures] = (["No captures yet", "Nothing captured yet"], ["No captures yet. Do something cool", "An empty album, for now"]),
        [GeemoMoment.ThemeSaved] = (["I saved your theme", "Your theme is saved"], ["Looking sharp", "New outfit, same me"]),
        [GeemoMoment.LaunchSettingsSaved] = (["I saved the launch settings", "Launch settings are saved"], ["Got it. Ready for launch", "Noted. Countdown when you are"]),
    };

    private readonly Dictionary<GeemoMoment, int> said = [];
    private readonly int start = Math.Abs(seed % 1000);

    public string Say(GeemoMoment moment, string name = "")
    {
        var turn = start + said.GetValueOrDefault(moment);
        said[moment] = said.GetValueOrDefault(moment) + 1;
        var (plain, cheeky) = Lines[moment];
        var line = turn % 4 == 3 ? cheeky[turn / 4 % cheeky.Length] : plain[turn % plain.Length];
        return string.Format(line, name);
    }

    public static bool IsCheeky(GeemoMoment moment, string line, string name) => Lines[moment].Cheeky.Any(l => string.Format(l, name) == line);
}
