using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GameVault.App;
using GameVault.Core;

namespace GameVault.App.Tests;

/// <summary>The Geemo mascot (issue #121): every mood draws, and no two moods look the same. Rendered off screen.</summary>
public sealed class GeemoArtTests
{
    private static byte[] Render(GeemoMood mood, int size)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen()) context.DrawImage(GeemoArt.Draw(mood), new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[size * size * 4];
        bitmap.CopyPixels(pixels, size * 4, 0);
        return pixels;
    }

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { failure = e; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw new Xunit.Sdk.XunitException(failure.ToString());
    }

    [Fact]
    public void EveryMoodHasItsOwnFace() => OnSta(() =>
    {
        var faces = Enum.GetValues<GeemoMood>().Select(m => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Render(m, 96)))).ToArray();
        Assert.Equal(8, faces.Length);
        Assert.Equal(faces.Length, faces.Distinct().Count());
    });

    [Fact]
    public void TheDrawingIsFrozenSquareAndNotEmpty() => OnSta(() =>
    {
        foreach (var mood in Enum.GetValues<GeemoMood>())
        {
            var image = GeemoArt.Draw(mood);
            Assert.True(image.IsFrozen);
            Assert.Equal(image.Width, image.Height, 1);
            Assert.Contains(Render(mood, 32), b => b != 0);
        }
    });
}
