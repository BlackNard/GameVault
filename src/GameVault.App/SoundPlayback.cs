using System.IO;
using System.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// Plays Geemo's sounds. Silent until an output is given (the running app does; tests never do). Windows plays one such sound at
/// a time, so a lesser one is left out while a more important one is still going.
/// </summary>
internal sealed class SoundPlayback
{
    public static SoundPlayback App { get; } = new();

    private readonly Dictionary<(GeemoSound, int), byte[]> waves = [];
    private DateTimeOffset busyUntil;
    private int busyPriority;

    public SoundSettings Settings { get; set; } = new();
    public Action<GeemoSound, byte[]>? Output { get; set; }
    public Func<bool> GameRunning { get; set; } = () => false;
    public Func<bool> Focused { get; set; } = () => true;
    public Func<DateTimeOffset> Now { get; set; } = () => DateTimeOffset.UtcNow;

    public void Play(GeemoSound sound)
    {
        if (Output is null || !SoundRules.ShouldPlay(sound, Settings, GameRunning(), Focused())) return;
        var now = Now();
        var priority = SoundRules.Priority(sound);
        if (now < busyUntil && priority < busyPriority) return;
        busyUntil = now + SoundSynth.Duration(sound);
        busyPriority = priority;
        if (!waves.TryGetValue((sound, Settings.Volume), out var wave)) waves[(sound, Settings.Volume)] = wave = SoundSynth.Wave(sound, Settings.Volume);
        Output(sound, wave);
    }

    /// <summary>What a pressed control sounds like, or nothing for the parts that repeat, such as scroll arrows.</summary>
    public static GeemoSound? PressOf(object control) => control switch
    {
        RepeatButton => null,
        RadioButton => GeemoSound.Tab,
        ToggleButton => GeemoSound.Toggle,
        Button { Tag: string } => GeemoSound.Tab,   // the side bar and page tabs carry the place they open
        _ => GeemoSound.Click,
    };

    /// <summary>The real speaker: each sound is loaded once and played without holding up the click.</summary>
    public static Action<GeemoSound, byte[]> Speaker()
    {
        var players = new Dictionary<byte[], SoundPlayer>();
        return (_, wave) =>
        {
            try
            {
                if (!players.TryGetValue(wave, out var player))
                {
                    player = new SoundPlayer(new MemoryStream(wave));
                    player.Load();
                    players[wave] = player;
                }
                player.Play();
            }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or TimeoutException) { }   // no sound device: stay quiet
        };
    }
}
