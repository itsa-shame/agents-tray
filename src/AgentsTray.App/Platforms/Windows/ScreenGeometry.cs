using System.Runtime.InteropServices;
using static AgentsTray.App.WinUI.NativeMethods;

namespace AgentsTray.App.WinUI;

internal enum TaskbarEdge
{
    Bottom,
    Top,
    Left,
    Right,
}

/// <summary>The monitor around the tray, its work area and scale, in physical pixels.</summary>
internal sealed record MonitorArea(RECT Monitor, RECT Work, double Scale)
{
    public TaskbarEdge Edge =>
        Work.Top > Monitor.Top ? TaskbarEdge.Top
        : Work.Left > Monitor.Left ? TaskbarEdge.Left
        : Work.Right < Monitor.Right ? TaskbarEdge.Right
        : TaskbarEdge.Bottom;
}

internal static class ScreenGeometry
{
    private const int MDT_EFFECTIVE_DPI = 0;
    private const double BaseDpi = 96.0;

    public static MonitorArea MonitorAround(RECT anchor)
    {
        var monitor = MonitorFromRect(ref anchor, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfoW(monitor, ref info);
        var scale = GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out var dpiX, out _) == 0 ? dpiX / BaseDpi : 1.0;
        return new MonitorArea(info.rcMonitor, info.rcWork, scale);
    }

    /// <summary>The taskbar's rectangle, used when the tray icon sits in the overflow flyout.</summary>
    public static RECT TaskbarRect()
    {
        var taskbar = FindWindowW("Shell_TrayWnd", null);
        var rect = new RECT();
        if (taskbar != IntPtr.Zero)
        {
            GetWindowRect(taskbar, out rect);
        }

        return rect;
    }

    /// <summary>The card's top-left corner: in the work-area corner next to the tray, like Windows flyouts.</summary>
    public static (int X, int Y) CardOrigin(MonitorArea area, int width, int height, int margin)
    {
        var work = area.Work;
        var x = area.Edge == TaskbarEdge.Left ? work.Left + margin : work.Right - margin - width;
        var y = area.Edge == TaskbarEdge.Top ? work.Top + margin : work.Bottom - margin - height;
        return (Math.Max(work.Left, x), Math.Max(work.Top, y));
    }

    /// <summary>Small-icon size at the taskbar's DPI (16 px at 100 %, 24 px at 150 %).</summary>
    public static int TrayIconSize()
    {
        var taskbar = FindWindowW("Shell_TrayWnd", null);
        var dpi = taskbar != IntPtr.Zero ? GetDpiForWindow(taskbar) : 96u;
        return GetSystemMetricsForDpi(SM_CXSMICON, dpi == 0 ? 96u : dpi);
    }
}
