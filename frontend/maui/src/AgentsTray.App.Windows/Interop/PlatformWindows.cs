using static AgentsTray.App.WinUI.Interop.NativeMethods;
using NativeWindow = Microsoft.UI.Xaml.Window;
using Window = Microsoft.Maui.Controls.Window;

namespace AgentsTray.App.WinUI.Interop;

/// <summary>The WinUI window behind a MAUI window, and the DWM attributes the card and the panel windows set on theirs.</summary>
internal static class PlatformWindows
{
    /// <summary>The WinUI window behind <paramref name="window" />; null until MAUI has made it.</summary>
    public static NativeWindow? Native(this Window window)
    {
        return window.Handler?.PlatformView as NativeWindow;
    }

    public static void SetDwm(IntPtr hwnd, int attribute, int value)
    {
        DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
    }
}
