using UIKit;

using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Interop;

/// <summary>
///     Catalyst's NSWindows (UINSWindow): Catalyst exposes none and creates each only after its scene connects, so a
///     window is looked up among the app's windows by the UIWindow it hosts, each time it is needed.
/// </summary>
internal static class CatalystWindows
{
    /// <summary>
    ///     The NSWindow hosting <paramref name="window" /> (UINSWindow lists its UIWindows as "uiWindows"); without that
    ///     property, the app's only UINSWindow. IntPtr.Zero until Catalyst has created it.
    /// </summary>
    public static IntPtr Find(UIWindow window)
    {
        var listsHosted = false;
        var host = IntPtr.Zero;
        var hosts = 0;
        foreach (var candidate in Items(Send(SharedApp, Sel("windows"))))
            if (RespondsTo(candidate, "uiWindows"))
            {
                listsHosted = true;
                var hosted = Send(candidate, Sel("uiWindows"));
                if (hosted != IntPtr.Zero && SendReturnBool(hosted, Sel("containsObject:"), window.Handle))
                    return candidate;
            }
            else if (ClassName(candidate) == "UINSWindow")
            {
                host = candidate;
                hosts++;
            }

        return !listsHosted && hosts == 1 ? host : IntPtr.Zero;
    }
}
