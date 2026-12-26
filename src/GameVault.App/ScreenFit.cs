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

    /// <summary>
    /// A taskbar that hides itself gives the window the whole screen and then slides over its edge when the mouse touches it, covering whatever is
    /// there. Room the size of the bar is kept free on that side (edge: 0 left, 1 top, 2 right, 3 bottom), so the last row stays reachable.
    /// </summary>
    internal static Thickness AutoHideReserve(bool autoHide, uint edge, PixelBox bar, PixelBox monitor, double dpiScaleX, double dpiScaleY)
    {
        if (!autoHide || bar.Right <= bar.Left || bar.Bottom <= bar.Top) return new Thickness(0);
        // A bar on another monitor does not cover this window.
        if (bar.Right <= monitor.Left || bar.Left >= monitor.Right || bar.Bottom <= monitor.Top || bar.Top >= monitor.Bottom) return new Thickness(0);
        var width = (bar.Right - bar.Left) / (dpiScaleX > 0 ? dpiScaleX : 1);
        var height = (bar.Bottom - bar.Top) / (dpiScaleY > 0 ? dpiScaleY : 1);
        return edge switch { 0 => new Thickness(width, 0, 0, 0), 1 => new Thickness(0, height, 0, 0), 2 => new Thickness(0, 0, width, 0), 3 => new Thickness(0, 0, 0, height), _ => new Thickness(0) };
    }

    /// <summary>Whether the taskbar hides itself, and where its bar is (it keeps its place while hidden).</summary>
    internal static bool TryTaskbar(out bool autoHide, out uint edge, out PixelBox bar)
    {
        autoHide = false; edge = 3; bar = default;
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        autoHide = ((nuint)SHAppBarMessage(4, ref data) & 1) != 0;      // ABM_GETSTATE, ABS_AUTOHIDE
        data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        if (SHAppBarMessage(5, ref data) == 0) return false;             // ABM_GETTASKBARPOS
        edge = data.Edge; bar = new(data.Bar.Left, data.Bar.Top, data.Bar.Right, data.Bar.Bottom);
        return true;
    }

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

    /// <summary>Where Windows should put a maximized window, relative to its monitor: exactly the usable area, so the taskbar is never covered.</summary>
    internal static PixelBox MaximizedBox(PixelBox monitor, PixelBox work) =>
        new(work.Left - monitor.Left, work.Top - monitor.Top, work.Right - monitor.Left, work.Bottom - monitor.Top);

    /// <summary>The window's rectangle and the usable area of the screen it is on, in pixels.</summary>
    internal static bool TryMeasure(nint hwnd, out PixelBox window, out PixelBox work)
    {
        window = default;
        if (hwnd == 0 || !GetWindowRect(hwnd, out var rect)) { work = default; return false; }
        window = new(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return TryWorkArea(hwnd, out _, out work);
    }

    /// <summary>The whole monitor and its usable area (without the taskbar), in pixels.</summary>
    internal static bool TryWorkArea(nint hwnd, out PixelBox monitor, out PixelBox work)
    {
        monitor = work = default;
        if (hwnd == 0) return false;
        var handle = MonitorFromWindow(hwnd, 2); // MONITOR_DEFAULTTONEAREST
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (handle == 0 || !GetMonitorInfo(handle, ref info)) return false;
        monitor = new(info.Monitor.Left, info.Monitor.Top, info.Monitor.Right, info.Monitor.Bottom);
        work = new(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
        return work.Right > work.Left && work.Bottom > work.Top;
    }

    /// <summary>
    /// Answers Windows' WM_GETMINMAXINFO so a maximized window is exactly the usable area. The message carries a MINMAXINFO whose
    /// maximized size (offset 8) and position (offset 16) are rewritten in place; the reserved point comes first, the track sizes last.
    /// </summary>
    internal static void LimitMaximized(nint hwnd, nint minMaxInfo)
    {
        if (minMaxInfo == 0 || !TryWorkArea(hwnd, out var monitor, out var work)) return;
        var box = MaximizedBox(monitor, work);
        Marshal.WriteInt32(minMaxInfo, 8, box.Right - box.Left);    // ptMaxSize.x
        Marshal.WriteInt32(minMaxInfo, 12, box.Bottom - box.Top);   // ptMaxSize.y
        Marshal.WriteInt32(minMaxInfo, 16, box.Left);               // ptMaxPosition.x
        Marshal.WriteInt32(minMaxInfo, 20, box.Top);                // ptMaxPosition.y
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left; public int Top; public int Right; public int Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData { public int Size; public nint Window; public uint CallbackMessage; public uint Edge; public NativeRect Bar; public nint Param; }
    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);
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
