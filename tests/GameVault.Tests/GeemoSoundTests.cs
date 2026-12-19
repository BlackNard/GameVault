using GameVault.Core;
using GameVault.Infrastructure.Storage;

namespace GameVault.Tests;

public sealed class GeemoSoundTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "GameVault sounds", Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(root, true); } catch (IOException) { } }
    private static readonly SoundSettings On = new();

    [Fact]
    public void NothingPlaysInTheBackgroundOrWhileAGameRunsExceptTheStartTune()
    {
        foreach (var sound in Enum.GetValues<GeemoSound>())
        {
            Assert.True(SoundRules.ShouldPlay(sound, On, gameRunning: false, focused: true));
            Assert.False(SoundRules.ShouldPlay(sound, On, gameRunning: false, focused: false));
            Assert.Equal(sound == GeemoSound.GameStart, SoundRules.ShouldPlay(sound, On, gameRunning: true, focused: true));
        }
    }

    [Fact]
    public void TheSwitchesSilenceWhatTheySay()
    {
        Assert.All(Enum.GetValues<GeemoSound>(), s => Assert.False(SoundRules.ShouldPlay(s, On with { On = false }, false, true)));
        var noClicks = On with { Clicks = false };
        foreach (var sound in new[] { GeemoSound.Click, GeemoSound.Tab, GeemoSound.Toggle, GeemoSound.Dialog })
            Assert.False(SoundRules.ShouldPlay(sound, noClicks, false, true));
        Assert.True(SoundRules.ShouldPlay(GeemoSound.SavesBackedUp, noClicks, false, true));
    }

    [Fact]
    public void AClickNeverCutsATuneShortButAProblemCutsAnything()
    {
        Assert.True(SoundRules.Priority(GeemoSound.Click) < SoundRules.Priority(GeemoSound.Notice));
        Assert.True(SoundRules.Priority(GeemoSound.Notice) < SoundRules.Priority(GeemoSound.SavesBackedUp));
        Assert.True(SoundRules.Priority(GeemoSound.SavesBackedUp) < SoundRules.Priority(GeemoSound.Problem));
    }

    [Fact]
    public void EverySoundIsAShortSoftWaveAndTheVolumeScalesIt()
    {
        var shapes = new HashSet<string>();
        foreach (var sound in Enum.GetValues<GeemoSound>())
        {
            var wave = SoundSynth.Wave(sound, 100);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wave, 0, 4));
            Assert.InRange(SoundSynth.Duration(sound), TimeSpan.FromMilliseconds(20), TimeSpan.FromSeconds(1.2));
            Assert.InRange(Peak(wave), 2000, 16000);                       // audible, never harsh
            Assert.InRange(Peak(SoundSynth.Wave(sound, 50)), Peak(wave) / 3, Peak(wave) * 2 / 3);
            Assert.True(shapes.Add(Convert.ToBase64String(wave)), sound + " sounds like another one");
        }
    }

    private static int Peak(byte[] wave)
    {
        var peak = 0;
        for (var i = 44; i + 1 < wave.Length; i += 2) peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(wave, i)));
        return peak;
    }

    [Fact]
    public void SoundsAreOnUntilChangedAndTheChoiceIsRemembered()
    {
        Directory.CreateDirectory(root);
        var paths = ApplicationPaths.FromRoot(root);
        Assert.Equal(new SoundSettings(true, true, 60), SoundPreference.Load(paths));
        SoundPreference.Save(paths, new SoundSettings(false, false, 30));
        Assert.Equal(new SoundSettings(false, false, 30), SoundPreference.Load(ApplicationPaths.FromRoot(root)));
    }
}
