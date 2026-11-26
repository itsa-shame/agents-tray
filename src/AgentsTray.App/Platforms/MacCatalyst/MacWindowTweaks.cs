using AgentsTray.Core.Design;
using AgentsTray.Core.Logging;
using static AgentsTray.App.Mac.ObjC;

namespace AgentsTray.App.Mac;

/// <summary>
/// Makes the card's NSWindow behave like a menu-bar panel: floating above other windows, without
/// the traffic-light buttons, not movable. Catalyst exposes no NSWindow, so it is found among the
/// app's windows; every message is checked with respondsToSelector first.
/// </summary>
internal static class MacWindowTweaks
{
    private const nint FloatingLevel = 3;
    private const nint CloseButton = 0;
    private const nint ZoomButton = 2;

    public static void MakeFloatingPanel()
    {
        var windows = Send(SharedApp, Sel("windows"));
        var count = windows == IntPtr.Zero ? 0 : SendReturnNInt(windows, Sel("count"));
        for (nint i = 0; i < count; i++)
        {
            var window = SendNInt(windows, Sel("objectAtIndex:"), i);
            if (ClassName(window).Contains("StatusBar", StringComparison.Ordinal))
            {
                continue;
            }

            if (RespondsTo(window, "setLevel:"))
            {
                SendNInt(window, Sel("setLevel:"), FloatingLevel);
            }

            if (RespondsTo(window, "setMovable:"))
            {
                SendBool(window, Sel("setMovable:"), false);
            }

            if (RespondsTo(window, "standardWindowButton:"))
            {
                for (var kind = CloseButton; kind <= ZoomButton; kind++)
                {
                    var button = SendNInt(window, Sel("standardWindowButton:"), kind);
                    if (button != IntPtr.Zero)
                    {
                        SendBool(button, Sel("setHidden:"), true);
                    }
                }
            }
        }
    }
}

/// <summary>The macOS accent colour (NSColor.controlAccentColor) in sRGB; null keeps the default blue.</summary>
internal static class MacAccent
{
    public static Rgba? Read(FileLog log)
    {
        try
        {
            var accent = Send(Class("NSColor"), Sel("controlAccentColor"));
            var srgb = Send(Class("NSColorSpace"), Sel("sRGBColorSpace"));
            var color = accent == IntPtr.Zero ? IntPtr.Zero : Send(accent, Sel("colorUsingColorSpace:"), srgb);
            if (color == IntPtr.Zero)
            {
                return null;
            }

            byte Channel(string selector) => (byte)Math.Clamp(Math.Round(SendReturnDouble(color, Sel(selector)) * 255), 0, 255);
            return new Rgba(Channel("redComponent"), Channel("greenComponent"), Channel("blueComponent"));
        }
        catch (EntryPointNotFoundException error)
        {
            log.Error("theme: could not read the accent colour", error);
            return null;
        }
    }
}
