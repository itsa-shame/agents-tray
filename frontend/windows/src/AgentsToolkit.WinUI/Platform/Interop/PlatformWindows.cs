using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Interop;

/// <summary>The DWM attributes the card and the panel windows set on theirs.</summary>
internal static class PlatformWindows
{
    public static void SetDwm(IntPtr hwnd, int attribute, int value)
    {
        DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
    }
}
