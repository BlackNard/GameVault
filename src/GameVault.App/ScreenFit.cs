using System.Runtime.InteropServices;
using System.Windows;

namespace GameVault.App;

/// <summary>
/// Keeps the window inside the part of the screen that is free of the taskbar. The size of the border a maximized window spills over the edge is
/// not the same on every PC (screen scaling, Windows version, taskbar position), so it is measured from the real window and screen instead of guessed.
/// </summary>
internal static class ScreenFit
{
    /// <summary>A rectangle in screen pixels.</summary>
    internal readonly record struct PixelBox(int Left, int Top, int Right, int Bottom);

    /// <summary>A little air under the last row, so nothing sits right against the screen edge or the taskbar.</summary>
    internal const double BottomBreath = 6;

    /// <summary>How far the window reaches past the usable screen area on each side, in layout units.</summary>
    internal static Thickness Overflow(PixelBox window, PixelBox work, double dpiScaleX, double dpiScaleY)
    {
        static double Part(int pixels, double scale) => Math.Max(0, pixels) / (scale > 0 ? scale : 1);
        return new Thickness(Part(work.Left - window.Left, dpiScaleX), Part(work.Top - window.Top, dpiScaleY),
            Part(window.Right - work.Right, dpiScaleX), Part(window.Bottom - work.Bottom, dpiScaleY));
    }

    /// <summary>The margin for a maximized window: what spills over, plus a little air at the bottom.</summary>
    internal static Thickness MaximizedMargin(Thickness overflow) => new(overflow.Left, overflow.Top, overflow.Right, overflow.Bottom + BottomBreath);

    /// <summary>The same rectangle, made no larger than the usable area and moved so that all of it is inside.</summary>
    internal static Rect FitInside(Rect bounds, Rect work)
    {
        if (work.IsEmpty || work.Width <= 0 || work.Height <= 0) return bounds;
        var width = Math.Min(bounds.Width, work.Width);
        var height = Math.Min(bounds.Height, work.Height);
        var left = Math.Min(Math.Max(bounds.Left, work.Left), work.Right - width);
        var top = Math.Min(Math.Max(bounds.Top, work.Top), work.Bottom - height);
        return new Rect(left, top, width, height);
    }

    /// <summary>The window's rectangle and the usable area of the screen it is on, in pixels.</summary>
    internal static bool TryMeasure(nint hwnd, out PixelBox window, out PixelBox work)
    {
        window = work = default;
        if (hwnd == 0 || !GetWindowRect(hwnd, out var rect)) return false;
        var monitor = MonitorFromWindow(hwnd, 2); // MONITOR_DEFAULTTONEAREST
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfo(monitor, ref info)) return false;
        window = new(rect.Left, rect.Top, rect.Right, rect.Bottom);
        work = new(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
        return work.Right > work.Left && work.Bottom > work.Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left; public int Top; public int Right; public int Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor; public NativeRect Work; public uint Flags; }
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint hwnd, out NativeRect rectangle);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
}
