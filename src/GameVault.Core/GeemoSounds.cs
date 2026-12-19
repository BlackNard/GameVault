namespace GameVault.Core;

public enum GeemoSound { Click, Tab, Toggle, Dialog, GameStart, SavesBackedUp, Notice, Problem, Recap, Talk }

/// <summary>The player's sound settings. On, with click sounds, at a middle volume until changed.</summary>
public sealed record SoundSettings(bool On = true, bool Clicks = true, int Volume = 60);

public static class SoundRules
{
    /// <summary>Choosing how loud is asking to hear it, so it also switches sounds on.</summary>
    public static SoundSettings WithVolume(SoundSettings settings, int volume) => settings with { On = true, Volume = volume };

    public static bool IsClick(GeemoSound sound) => sound is GeemoSound.Click or GeemoSound.Tab or GeemoSound.Toggle or GeemoSound.Dialog;

    /// <summary>Silent in the background and while a game runs; the start tune is the one that goes with a game.</summary>
    public static bool ShouldPlay(GeemoSound sound, SoundSettings settings, bool gameRunning, bool focused) =>
        settings.On && settings.Volume > 0 && focused && (!gameRunning || sound == GeemoSound.GameStart) && (settings.Clicks || !IsClick(sound));

    /// <summary>A sound still playing is only cut off by one at least as important.</summary>
    public static int Priority(GeemoSound sound) => sound switch
    {
        GeemoSound.Problem => 3,
        GeemoSound.GameStart or GeemoSound.SavesBackedUp or GeemoSound.Recap => 2,
        GeemoSound.Notice => 1,
        _ => 0,
    };
}
