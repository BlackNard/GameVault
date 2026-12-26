using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Windows;

namespace GameVault.App.Tests;

/// <summary>A maximized window with its own title bar spills over the screen edge by the resize border, hiding what sits at the bottom (the tour's "Skip the tour" button).</summary>
public sealed class MaximizedWindowTests
{
    private static string Source(string file, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GameVault.App", file));

    [Fact]
    public void MaximizedContentIsPulledBackInsideTheScreen()
    {
        var border = new Thickness(8);
        Assert.Equal(border, WindowChromeBehavior.MaximizedInset(WindowState.Maximized, border));
        Assert.Equal(new Thickness(0), WindowChromeBehavior.MaximizedInset(WindowState.Normal, border));
        Assert.Equal(new Thickness(0), WindowChromeBehavior.MaximizedInset(WindowState.Minimized, border));
    }

    [Fact]
    public void WindowsIsToldToMaximizeOnlyOverTheUsableArea()
    {
        // 2560 x 1440 with a 48 px taskbar along the bottom; and a second monitor to the left (negative origin) with the taskbar on the left.
        Assert.Equal(new ScreenFit.PixelBox(0, 0, 2560, 1392), ScreenFit.MaximizedBox(new(0, 0, 2560, 1440), new(0, 0, 2560, 1392)));
        Assert.Equal(new ScreenFit.PixelBox(48, 0, 1920, 1080), ScreenFit.MaximizedBox(new(-1920, 0, 0, 1080), new(-1872, 0, 0, 1080)));

        var info = Marshal.AllocHGlobal(40);
        try
        {
            for (var offset = 0; offset < 40; offset += 4) Marshal.WriteInt32(info, offset, 7);
            // Not a real window, so nothing is measured and nothing is touched.
            ScreenFit.LimitMaximized(0, info);
            ScreenFit.LimitMaximized(12345, 0);
            for (var offset = 0; offset < 40; offset += 4) Assert.Equal(7, Marshal.ReadInt32(info, offset));
        }
        finally { Marshal.FreeHGlobal(info); }

        var source = Source("MainWindow.Tray.cs");
        Assert.Contains("AddHook(LimitMaximizedSize)", source);
        Assert.Contains("0x0024", source);                         // WM_GETMINMAXINFO
        Assert.Contains("Window fit:", source);                   // what was measured goes to the log
        Assert.Contains("SourceInitialized += HookMaximizedSize", Source("MainWindow.xaml.cs"));
    }

    [Fact]
    public void ATaskbarThatHidesItselfLeavesItsOwnHeightFreeOnItsSide()
    {
        var monitor = new ScreenFit.PixelBox(0, 0, 2560, 1440);
        var bottom = new ScreenFit.PixelBox(0, 1392, 2560, 1440);                // 48 px bar, scaling 100 %
        Assert.Equal(new Thickness(0, 0, 0, 48), ScreenFit.AutoHideReserve(true, 3, bottom, monitor, 1, 1));
        Assert.Equal(new Thickness(0, 0, 0, 38.4), ScreenFit.AutoHideReserve(true, 3, new(0, 1380, 2560, 1440), monitor, 1.5625, 1.5625));
        Assert.Equal(new Thickness(0), ScreenFit.AutoHideReserve(false, 3, bottom, monitor, 1, 1));            // a bar that stays does not need it
        Assert.Equal(new Thickness(0, 48, 0, 0), ScreenFit.AutoHideReserve(true, 1, new(0, 0, 2560, 48), monitor, 1, 1));
        Assert.Equal(new Thickness(60, 0, 0, 0), ScreenFit.AutoHideReserve(true, 0, new(0, 0, 60, 1440), monitor, 1, 1));
        Assert.Equal(new Thickness(0), ScreenFit.AutoHideReserve(true, 3, new(2560, 1392, 5120, 1440), monitor, 1, 1)); // the bar is on another monitor
        Assert.Equal(new Thickness(0), ScreenFit.AutoHideReserve(true, 3, default, monitor, 1, 1));
        var tray = Source("MainWindow.Tray.cs");
        Assert.Equal(2, tray.Split("ScreenFit.AutoHideReserve").Length - 1);     // the maximized window and the restored one
        // MainWindow is the only window with its own title bar; everything else is drawn inside it (or is a native dialog), so one margin covers it.
        var users = Directory.GetFiles(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "GameVault.App", "MainWindow.xaml")))!)), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("WindowChromeBehavior.Apply(")).Select(Path.GetFileName).ToArray();
        Assert.Equal(new[] { "MainWindow.Navigation.cs" }, users.Where(name => name != "WindowChromeBehavior.cs").ToArray());
    }

    [Fact]
    public void TheMainWindowAppliesTheInsetWhenItsStateChanges()
    {
        Assert.Contains("x:Name=\"WindowRoot\"", Source("MainWindow.xaml"));
        var tray = Source("MainWindow.Tray.cs");
        Assert.Contains("WindowChromeBehavior.MaximizedInset", tray);
        Assert.Contains("WindowRoot.Margin", tray);
        Assert.Contains("Loaded +=", Source("MainWindow.xaml.cs"));
    }

    [Fact]
    public void WhatReachesPastTheUsableScreenIsMeasuredNotGuessed()
    {
        // 1080p at 125 % scaling with a taskbar of 48 px along the bottom: Windows grows the window by 10 px on every side.
        var work = new ScreenFit.PixelBox(0, 0, 1920, 1032);
        var window = new ScreenFit.PixelBox(-10, -10, 1930, 1042);
        var over = ScreenFit.Overflow(window, work, 1.25, 1.25);
        Assert.Equal(new Thickness(8, 8, 8, 8), over);
        Assert.Equal(new Thickness(8, 8, 8, 8 + ScreenFit.BottomBreath), ScreenFit.MaximizedMargin(over));
    }

    [Fact]
    public void AWindowThatFitsNeedsNoMarginAndATaskbarOnTheSideIsHandled()
    {
        Assert.Equal(new Thickness(0), ScreenFit.Overflow(new(0, 0, 1920, 1032), new(0, 0, 1920, 1032), 1, 1));
        Assert.Equal(new Thickness(0, 0, 0, 0), ScreenFit.Overflow(new(100, 100, 900, 700), new(0, 0, 1920, 1032), 1, 1));
        // Taskbar on the left (work area starts at 60): the left edge is the one that spills.
        Assert.Equal(new Thickness(70, 0, 0, 0), ScreenFit.Overflow(new(-10, 0, 1920, 1080), new(60, 0, 1920, 1080), 1, 1));
        // A window that does not move or has a bad scale never divides by zero.
        Assert.Equal(new Thickness(0, 0, 0, 0), ScreenFit.Overflow(new(0, 0, 10, 10), new(0, 0, 10, 10), 0, 0));
    }

    [Theory]
    [InlineData(0, 0, 1280, 850, 0, 0, 1536, 826, 0, 0, 1280, 826)]       // taller than the room under 125 % scaling: shorter
    [InlineData(300, 200, 1280, 850, 0, 0, 1536, 826, 256, 0, 1280, 826)]  // and moved back inside
    [InlineData(0, 0, 1280, 850, 0, 0, 1920, 1032, 0, 0, 1280, 850)]       // plenty of room: untouched
    [InlineData(0, 0, 2000, 900, 0, 0, 1536, 826, 0, 0, 1536, 826)]
    public void ARestoredWindowIsKeptInsideTheUsableArea(double l, double t, double w, double h, double wl, double wt, double ww, double wh, double el, double et, double ew, double eh) =>
        Assert.Equal(new Rect(el, et, ew, eh), ScreenFit.FitInside(new Rect(l, t, w, h), new Rect(wl, wt, ww, wh)));

    [Fact]
    public void TheMainWindowMeasuresTheScreenWhenItsStateOrSizeChanges()
    {
        var tray = Source("MainWindow.Tray.cs");
        Assert.Contains("ScreenFit.TryMeasure", tray);
        Assert.Contains("FitRestoredWindow", tray);
        Assert.Contains("SizeChanged +=", Source("MainWindow.xaml.cs"));
        Assert.Contains("DpiChanged +=", Source("MainWindow.xaml.cs"));
    }
}
