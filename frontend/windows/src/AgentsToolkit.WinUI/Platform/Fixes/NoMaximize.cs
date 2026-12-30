using System.Runtime.InteropServices;

namespace AgentsToolkit.WinUI.Platform.Fixes;

/// <summary>
///     Keeps a window from being maximized, whatever MAUI marks as its title bar: a double click on the
///     non-client area (MAUI's caption region, the top border) and the system's maximize command
///     (Win+Up, the window menu) are swallowed by a subclass of the window. The presenter's
///     IsMaximizable alone did not stop the double click on the card's top edge.
/// </summary>
internal static class NoMaximize
{
    private const uint WM_NCDESTROY = 0x0082;
    private const uint WM_NCLBUTTONDBLCLK = 0x00A3;
    private const uint WM_SYSCOMMAND = 0x0112;
    private const int SC_MAXIMIZE = 0xF030;
    private const int SystemCommandMask = 0xFFF0;
    private static readonly UIntPtr SubclassId = 0x4154;

    // Kept in a field: the native side calls it for the window's lifetime.
    private static readonly SubclassProc Proc = WindowProc;
    private static readonly HashSet<IntPtr> Subclassed = [];

    public static void Apply(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero && Subclassed.Add(hwnd) && !SetWindowSubclass(hwnd, Proc, SubclassId, UIntPtr.Zero))
            Subclassed.Remove(hwnd);
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        switch (message)
        {
            case WM_NCLBUTTONDBLCLK:
                return IntPtr.Zero;
            case WM_SYSCOMMAND when ((int)wParam & SystemCommandMask) == SC_MAXIMIZE:
                return IntPtr.Zero;
            case WM_NCDESTROY:
                RemoveWindowSubclass(hwnd, Proc, SubclassId);
                Subclassed.Remove(hwnd);
                break;
        }

        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id, UIntPtr data);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id,
        UIntPtr data);
}