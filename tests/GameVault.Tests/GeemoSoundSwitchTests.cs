using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoSoundSwitchTests
{
    [Fact]
    public void PickingAVolumeMeansTheSoundsAreWantedOn()
    {
        var off = new SoundSettings(On: false, Clicks: false, Volume: 30);
        Assert.Equal(new SoundSettings(On: true, Clicks: false, Volume: 100), SoundRules.WithVolume(off, 100));
    }

    [Fact]
    public void TheTourSaysPlainlyThatItMutes()
    {
        var mute = GeemoTour.Script(false).SelectMany(s => s.Replies).Single(r => r.Action == TourAction.SoundsOff);
        Assert.Equal("Mute sounds", mute.Text);
        Assert.Contains("Settings", mute.Answer);
    }
}
