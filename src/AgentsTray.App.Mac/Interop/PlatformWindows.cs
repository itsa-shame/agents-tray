using UIKit;

namespace AgentsTray.App.Mac.Interop;

/// <summary>The UIKit window and scene behind a MAUI window, and the NSWindow Catalyst hosts it in.</summary>
internal static class PlatformWindows
{
    /// <summary>The UIWindow behind <paramref name="window" />; null until MAUI has made it.</summary>
    public static UIWindow? Native(this Window window)
    {
        return window.Handler?.PlatformView as UIWindow;
    }

    public static UIWindowScene? Scene(this Window window)
    {
        return window.Native()?.WindowScene;
    }

    /// <summary>The NSWindow hosting <paramref name="window" /> (<see cref="CatalystWindows.Find" />); IntPtr.Zero until there is one.</summary>
    public static IntPtr NSWindow(this Window window)
    {
        return window.Native() is { } native ? CatalystWindows.Find(native) : IntPtr.Zero;
    }
}
