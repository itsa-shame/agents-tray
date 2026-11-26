using AgentsTray.Core.Design;
using AgentsTray.UI.Platform;
using Microsoft.Win32;

namespace AgentsTray.App.WinUI;

/// <summary>Reads the Windows theme like a WinUI app: app light/dark, transparency, accent colour, taskbar light/dark.</summary>
internal static class WindowsTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string DwmKey = @"Software\Microsoft\Windows\DWM";

    public static ThemeInfo Read() => new(
        LightApps: ReadDword(PersonalizeKey, "AppsUseLightTheme") is not 0,
        Transparency: ReadDword(PersonalizeKey, "EnableTransparency") is not 0,
        Accent: Palette.FromAbgr(ReadDword(DwmKey, "AccentColor") is { } value ? unchecked((uint)value) : null),
        // The taskbar has its own mode, which the tray icon follows.
        LightPanel: ReadDword(PersonalizeKey, "SystemUsesLightTheme") is 1);

    private static int? ReadDword(string key, string name)
    {
        using var subKey = Registry.CurrentUser.OpenSubKey(key);
        return subKey?.GetValue(name) is int value ? value : null;
    }
}
