using AgentsTray.Core.Design;
using AgentsTray.Core.Logging;
using static AgentsTray.App.Mac.ObjC;

namespace AgentsTray.App.Mac;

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
