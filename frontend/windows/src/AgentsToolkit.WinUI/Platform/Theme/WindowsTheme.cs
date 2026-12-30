using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Design;
using Microsoft.Win32;

using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Theme;

/// <summary>
///     Reads the Windows theme like a WinUI app: app light/dark, transparency, accent colour, taskbar light/dark, and
///     whether animations are on (Settings › Accessibility › Visual effects).
/// </summary>
internal static class WindowsTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string DwmKey = @"Software\Microsoft\Windows\DWM";

    public static ThemeInfo Read()
    {
        return new ThemeInfo(
            ReadDword(PersonalizeKey, "AppsUseLightTheme") is not 0,
            ReadDword(PersonalizeKey, "EnableTransparency") is not 0,
            Palette.FromAbgr(ReadDword(DwmKey, "AccentColor") is { } value ? unchecked((uint)value) : null),
            // The taskbar has its own mode, which the tray icon follows.
            ReadDword(PersonalizeKey, "SystemUsesLightTheme") is 1,
            AnimationsEnabled());
    }

    /// <summary>On when Windows does not say.</summary>
    private static bool AnimationsEnabled()
    {
        return !SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, out var enabled, 0) || enabled != 0;
    }

    private static int? ReadDword(string key, string name)
    {
        using var subKey = Registry.CurrentUser.OpenSubKey(key);
        return subKey?.GetValue(name) is int value ? value : null;
    }
}