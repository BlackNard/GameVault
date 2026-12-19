namespace GameVault.Core;

/// <summary>
/// Makes Geemo's sounds from nothing: short retro blips and tunes as 16-bit mono waves. They are synthesised here, so there is no
/// sound file to download or license.
/// </summary>
public static class SoundSynth
{
    private const int Rate = 22050;
    private const double Loudest = 12000;

    // Each note: pitch in hertz and length in milliseconds. A square wave is brighter than a triangle one.
    private static (bool Square, (double Hz, int Ms)[] Notes) Score(GeemoSound sound) => sound switch
    {
        GeemoSound.Click => (false, [(880, 45)]),
        GeemoSound.Tab => (false, [(660, 30), (990, 45)]),
        GeemoSound.Toggle => (false, [(520, 35), (780, 55)]),
        GeemoSound.Dialog => (false, [(440, 60), (660, 80)]),
        GeemoSound.GameStart => (true, [(392, 90), (523, 90), (659, 90), (784, 220)]),
        GeemoSound.SavesBackedUp => (false, [(659, 90), (880, 90), (1319, 200)]),
        GeemoSound.Notice => (false, [(784, 90), (1047, 160)]),
        GeemoSound.Problem => (true, [(330, 140), (247, 260)]),
        GeemoSound.Talk => (false, [(520, 40), (700, 35), (600, 40), (820, 55)]),
        _ => (true, [(523, 110), (523, 70), (659, 110), (784, 110), (1047, 360)]),
    };

    public static TimeSpan Duration(GeemoSound sound) => TimeSpan.FromMilliseconds(Score(sound).Notes.Sum(n => n.Ms));

    public static byte[] Wave(GeemoSound sound, int volume)
    {
        var (square, notes) = Score(sound);
        var samples = new List<short>();
        var level = Loudest * Math.Clamp(volume, 0, 100) / 100 * (square ? 0.6 : 1);
        foreach (var (hz, ms) in notes)
        {
            var count = Rate * ms / 1000;
            for (var i = 0; i < count; i++)
            {
                var phase = i * hz / Rate % 1;
                var wave = square ? (phase < 0.5 ? 1 : -1) : 4 * Math.Abs(phase - 0.5) - 1;
                // A short rise and a fall to silence, so no note clicks.
                var fade = Math.Min(1, i / (Rate * 0.004)) * Math.Pow(1 - (double)i / count, 1.5);
                samples.Add((short)(wave * fade * level));
            }
        }
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var bytes = samples.Count * 2;
        writer.Write("RIFF"u8); writer.Write(36 + bytes); writer.Write("WAVEfmt "u8);
        writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2); writer.Write((short)2); writer.Write((short)16);
        writer.Write("data"u8); writer.Write(bytes);
        foreach (var sample in samples) writer.Write(sample);
        writer.Flush();
        return stream.ToArray();
    }
}
