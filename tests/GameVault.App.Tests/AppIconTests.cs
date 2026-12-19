using System.Reflection;
using System.Windows.Media.Imaging;
using GameVault.App;

namespace GameVault.App.Tests;

public sealed class AppIconTests
{
    [Fact]
    public void Embedded_icon_decodes_at_small_and_large_sizes_without_starting_the_app()
    {
        var uri = new Uri("/GameVault;component/Assets/GameVault.ico", UriKind.Relative);
        using var stream = System.Windows.Application.GetResourceStream(uri)!.Stream;
        var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Assert.Contains(decoder.Frames, frame => frame.PixelWidth == 16);
        Assert.Contains(decoder.Frames, frame => frame.PixelWidth == 256);
        // Nothing is cut off: the outermost row at the top and bottom stays empty in the large drawings.
        foreach (var frame in decoder.Frames.Where(f => f.PixelWidth >= 48))
        {
            var row = new byte[frame.PixelWidth * 4];
            foreach (var y in new[] { 0, frame.PixelHeight - 1 })
            {
                new FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(new System.Windows.Int32Rect(0, y, frame.PixelWidth, 1), row, row.Length, 0);
                Assert.All(row.Where((_, i) => i % 4 == 3), alpha => Assert.InRange(alpha, 0, 40));
            }
        }
        using var trayIcon = AppIcon.LoadTrayIcon();
        Assert.True(trayIcon.Width > 0);
    }
}
