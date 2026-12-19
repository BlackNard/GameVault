using GameVault.Core;

namespace GameVault.Infrastructure.Storage;

/// <summary>The sound settings in their own file (<c>Data/sounds.txt</c>), so older versions are unaffected.</summary>
public static class SoundPreference
{
    private static string Document(ApplicationPaths paths) => Path.Combine(paths.Data, "sounds.txt");

    public static SoundSettings Load(ApplicationPaths paths)
    {
        var settings = new SoundSettings();
        try
        {
            if (!File.Exists(Document(paths))) return settings;
            foreach (var line in File.ReadAllLines(Document(paths)))
            {
                var parts = line.Split('=', 2);
                if (parts.Length != 2 || !int.TryParse(parts[1], out var value)) continue;
                settings = parts[0] switch
                {
                    "on" => settings with { On = value != 0 },
                    "clicks" => settings with { Clicks = value != 0 },
                    "volume" => settings with { Volume = Math.Clamp(value, 0, 100) },
                    _ => settings,
                };
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return settings;
    }

    public static void Save(ApplicationPaths paths, SoundSettings settings)
    {
        Directory.CreateDirectory(paths.Data);
        File.WriteAllLines(Document(paths), [$"on={(settings.On ? 1 : 0)}", $"clicks={(settings.Clicks ? 1 : 0)}", $"volume={settings.Volume}"]);
    }
}
