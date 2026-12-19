using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GameVault.Core;

namespace GameVault.App.Tests;

public sealed class SoundPlayingTests
{
    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception error) { failure = error; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    [Fact]
    public void ALesserSoundDoesNotCutOneStillPlaying()
    {
        var heard = new List<GeemoSound>();
        var now = DateTimeOffset.UnixEpoch;
        var sounds = new SoundPlayback { Output = (sound, _) => heard.Add(sound), Now = () => now };
        sounds.Play(GeemoSound.SavesBackedUp);
        sounds.Play(GeemoSound.Click);
        sounds.Play(GeemoSound.Notice);
        sounds.Play(GeemoSound.Problem);
        now += TimeSpan.FromSeconds(3);
        sounds.Play(GeemoSound.Click);
        Assert.Equal([GeemoSound.SavesBackedUp, GeemoSound.Problem, GeemoSound.Click], heard);
    }

    [Fact]
    public void NothingPlaysWithoutAPlayerOrWhileAGameRuns()
    {
        var heard = new List<GeemoSound>();
        new SoundPlayback().Play(GeemoSound.Click);   // no output: nothing to do, nothing thrown
        var sounds = new SoundPlayback { Output = (sound, _) => heard.Add(sound), GameRunning = () => true };
        sounds.Play(GeemoSound.Notice);
        Assert.Empty(heard);
    }

    [Fact]
    public void APressSoundsLikeWhatWasPressed() => Sta(() =>
    {
        Assert.Equal(GeemoSound.Click, SoundPlayback.PressOf(new Button()));
        Assert.Equal(GeemoSound.Toggle, SoundPlayback.PressOf(new CheckBox()));
        Assert.Equal(GeemoSound.Tab, SoundPlayback.PressOf(new RadioButton()));
        Assert.Equal(GeemoSound.Tab, SoundPlayback.PressOf(new Button { Tag = "Saves" }));
        Assert.Null(SoundPlayback.PressOf(new RepeatButton()));      // scroll bars and arrows stay quiet
    });
}
