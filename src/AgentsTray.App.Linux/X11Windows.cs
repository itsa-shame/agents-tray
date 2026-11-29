using System.Diagnostics;
using System.Runtime.InteropServices;
using AgentsTray.Core.Platform;

namespace AgentsTray.App.Linux;

/// <summary>
/// The X11 calls GTK 4 no longer wraps: choosing the X11 backend, a window's work area, and a window asking for its
/// position (WM_NORMAL_HINTS with USPosition, which Mutter honours instead of placing the window itself). GTK maps the
/// window and, in an idle right after, rewrites those hints without a position; Mutter reads them only when it handles
/// the map, so it usually sees GTK's. <see cref="WaitUntilManaged"/> therefore holds the UI thread until Mutter has taken
/// the window on, and the window is moved once more: GTK has drawn nothing yet, and Mutter shows an X11 window only
/// with its first frame, so nobody sees where Mutter put it.
/// </summary>
internal static class X11Windows
{
    private const string GtkLibrary = "libgtk-4.so.1";
    private const string GObjectLibrary = "libgobject-2.0.so.0";
    private const string X11Library = "libX11.so.6";
    private const long USPosition = 1 << 0;
    private const long PPosition = 1 << 2;

    /// <summary>Asks GTK for its X11 backend; only before GTK opens its display.</summary>
    public static void UseX11Backend() => gdk_set_allowed_backends("x11");

    /// <summary>Whether the window's display is an X11 one (XWayland or an X11 session).</summary>
    public static bool IsX11(Gtk.Window window) =>
        Marshal.PtrToStringUTF8(g_type_name_from_instance(Pointer(window.GetDisplay()))) == "GdkX11Display";

    /// <summary>
    /// The work area (without panels and docks) of the monitor holding <paramref name="point"/>, else of the one holding
    /// the window, in logical pixels; null before the window has a surface.
    /// </summary>
    public static PixelRect? WorkArea(Gtk.Window window, (double X, double Y)? point)
    {
        if (window.GetSurface() is not { } surface)
        {
            return null;
        }

        var display = window.GetDisplay();
        var monitor = point is { } at ? MonitorAt(display, at) : null;
        monitor ??= display.GetMonitorAtSurface(surface);
        if (monitor is null)
        {
            return null;
        }

        gdk_x11_monitor_get_workarea(Pointer(monitor), out var area);
        return area.Width > 0 && area.Height > 0 ? new PixelRect(area.X, area.Y, area.Width, area.Height) : null;
    }

    /// <summary>
    /// Moves the realized window to (<paramref name="x"/>, <paramref name="y"/>) in logical pixels and marks the position
    /// as chosen, so the window manager keeps it when the window is mapped next.
    /// </summary>
    public static void Place(Gtk.Window window, double x, double y)
    {
        if (window.GetSurface() is not { } surface)
        {
            return;
        }

        var scale = Math.Max(1, surface.GetScaleFactor());
        var left = (int)Math.Round(x * scale);
        var top = (int)Math.Round(y * scale);
        var xdisplay = gdk_x11_display_get_xdisplay(Pointer(window.GetDisplay()));
        var xid = gdk_x11_surface_get_xid(Pointer(surface));
        if (xdisplay == IntPtr.Zero || xid == 0)
        {
            return;
        }

        var hints = new XSizeHints();
        XGetWMNormalHints(xdisplay, xid, ref hints, out _);
        hints.Flags |= (nint)(USPosition | PPosition);
        hints.X = left;
        hints.Y = top;
        XSetWMNormalHints(xdisplay, xid, ref hints);
        XMoveWindow(xdisplay, xid, left, top);
        XFlush(xdisplay);
    }

    /// <summary>
    /// Blocks until the window manager has taken the mapped window on (its WM_STATE says Normal), at most
    /// <paramref name="limit"/>; false when it did not in time. Runs on the UI thread, so GTK can neither rewrite the
    /// window's hints nor draw it meanwhile.
    /// </summary>
    public static bool WaitUntilManaged(Gtk.Window window, TimeSpan limit, out TimeSpan waited)
    {
        var watch = Stopwatch.StartNew();
        waited = TimeSpan.Zero;
        if (window.GetSurface() is not { } surface)
        {
            return false;
        }

        var xdisplay = gdk_x11_display_get_xdisplay(Pointer(window.GetDisplay()));
        var xid = gdk_x11_surface_get_xid(Pointer(surface));
        if (xdisplay == IntPtr.Zero || xid == 0)
        {
            return false;
        }

        var wmState = XInternAtom(xdisplay, "WM_STATE", 0);
        while (watch.Elapsed < limit)
        {
            if (StateOf(xdisplay, xid, wmState) == NormalState)
            {
                waited = watch.Elapsed;
                return true;
            }

            Thread.Sleep(1);
        }

        waited = watch.Elapsed;
        return false;
    }

    private const long NormalState = 1;

    /// <summary>The first value of the window's WM_STATE (a round trip, which also flushes GTK's map request); -1 when it has none.</summary>
    private static long StateOf(IntPtr xdisplay, nuint xid, nuint wmState)
    {
        var status = XGetWindowProperty(xdisplay, xid, wmState, 0, 2, 0, wmState, out _, out var format, out var items, out _, out var data);
        try
        {
            return status == 0 && format == 32 && items > 0 && data != IntPtr.Zero ? Marshal.ReadInt64(data) : -1;
        }
        finally
        {
            if (data != IntPtr.Zero)
            {
                XFree(data);
            }
        }
    }

    private static Gdk.Monitor? MonitorAt(Gdk.Display display, (double X, double Y) point)
    {
        var monitors = display.GetMonitors();
        for (uint i = 0; i < monitors.GetNItems(); i++)
        {
            if (monitors.GetObject(i) is Gdk.Monitor monitor)
            {
                monitor.GetGeometry(out var geometry);
                if (new PixelRect(geometry.X, geometry.Y, geometry.Width, geometry.Height).Contains(point.X, point.Y))
                {
                    return monitor;
                }
            }
        }

        return null;
    }

    private static IntPtr Pointer(GObject.Object value) => value.Handle.DangerousGetHandle();

    [StructLayout(LayoutKind.Sequential)]
    private struct GdkRectangle
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }

    /// <summary>Xlib's XSizeHints (flags is a C long).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct XSizeHints
    {
        public nint Flags;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int MinWidth;
        public int MinHeight;
        public int MaxWidth;
        public int MaxHeight;
        public int WidthInc;
        public int HeightInc;
        public int MinAspectX;
        public int MinAspectY;
        public int MaxAspectX;
        public int MaxAspectY;
        public int BaseWidth;
        public int BaseHeight;
        public int WinGravity;
    }

    [DllImport(GtkLibrary)]
    private static extern void gdk_set_allowed_backends([MarshalAs(UnmanagedType.LPUTF8Str)] string backends);

    [DllImport(GtkLibrary)]
    private static extern IntPtr gdk_x11_display_get_xdisplay(IntPtr display);

    [DllImport(GtkLibrary)]
    private static extern nuint gdk_x11_surface_get_xid(IntPtr surface);

    [DllImport(GtkLibrary)]
    private static extern void gdk_x11_monitor_get_workarea(IntPtr monitor, out GdkRectangle workarea);

    [DllImport(GObjectLibrary)]
    private static extern IntPtr g_type_name_from_instance(IntPtr instance);

    [DllImport(X11Library)]
    private static extern int XGetWMNormalHints(IntPtr display, nuint window, ref XSizeHints hints, out nint supplied);

    [DllImport(X11Library)]
    private static extern void XSetWMNormalHints(IntPtr display, nuint window, ref XSizeHints hints);

    [DllImport(X11Library)]
    private static extern int XMoveWindow(IntPtr display, nuint window, int x, int y);

    [DllImport(X11Library)]
    private static extern int XFlush(IntPtr display);

    [DllImport(X11Library)]
    private static extern nuint XInternAtom(IntPtr display, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int onlyIfExists);

    /// <summary>Xlib's XGetWindowProperty: format-32 data comes as C longs.</summary>
    [DllImport(X11Library)]
    private static extern int XGetWindowProperty(IntPtr display, nuint window, nuint property, nint offset, nint length, int delete,
        nuint requestedType, out nuint actualType, out int actualFormat, out nuint items, out nuint bytesAfter, out IntPtr data);

    [DllImport(X11Library)]
    private static extern int XFree(IntPtr data);
}
