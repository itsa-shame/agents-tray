using AgentsTray.Core.Design;
using Microsoft.Extensions.Logging;
using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Theme;

/// <summary>The macOS accent colour (NSColor.controlAccentColor) in sRGB; null keeps the default blue.</summary>
internal static class MacAccent
{
    public static Rgba? Read(ILogger logger)
    {
        try
        {
            var accent = Send(Class("NSColor"), Sel("controlAccentColor"));
            var srgb = Send(Class("NSColorSpace"), Sel("sRGBColorSpace"));
            var color = accent == IntPtr.Zero ? IntPtr.Zero : Send(accent, Sel("colorUsingColorSpace:"), srgb);
            if (color == IntPtr.Zero) return null;

            byte Channel(string selector)
            {
                return (byte)Math.Clamp(Math.Round(SendReturnDouble(color, Sel(selector)) * 255), 0, 255);
            }

            return new Rgba(Channel("redComponent"), Channel("greenComponent"), Channel("blueComponent"));
        }
        catch (EntryPointNotFoundException error)
        {
            logger.LogError(error, "theme: could not read the accent colour");
            return null;
        }
    }
}