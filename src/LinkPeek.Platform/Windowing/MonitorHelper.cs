using System.Runtime.InteropServices;
using LinkPeek.Core.Placement;

namespace LinkPeek.Platform.Windowing;

/// <summary>
/// Resolves cursor position and monitor work-area bounds in device-independent pixels (DIPs).
/// </summary>
public static class MonitorHelper
{
    private const uint MonitorDefaultToNearest = 2;
    private const int MdtEffectiveDpi = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    /// <summary>
    /// Returns the cursor position and the work area of the monitor under the cursor, both in WPF DIPs.
    /// </summary>
    public static (double CursorX, double CursorY, RectD WorkArea) GetCursorAndWorkAreaDips()
    {
        if (!GetCursorPos(out POINT pt))
        {
            return (100, 100, new RectD(0, 0, 1280, 720));
        }

        IntPtr monitor = MonitorFromPoint(pt, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return (pt.X, pt.Y, new RectD(0, 0, 1280, 720));
        }

        MONITORINFO info = new() { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfoW(monitor, ref info))
        {
            return (pt.X, pt.Y, new RectD(0, 0, 1280, 720));
        }

        double scale = 1.0;
        try
        {
            if (GetDpiForMonitor(monitor, MdtEffectiveDpi, out uint dpiX, out _) == 0 && dpiX > 0)
            {
                scale = dpiX / 96.0;
            }
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }

        RectD workArea = new(
            info.rcWork.Left / scale,
            info.rcWork.Top / scale,
            (info.rcWork.Right - info.rcWork.Left) / scale,
            (info.rcWork.Bottom - info.rcWork.Top) / scale);

        return (pt.X / scale, pt.Y / scale, workArea);
    }
}
