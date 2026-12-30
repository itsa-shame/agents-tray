using System.Security;
using AgentsToolkit.Core.Platform;
using Microsoft.Win32;

namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>
///     The version WinGet's uninstall entry records (HKCU, then HKLM); nothing on other systems or in a sandbox
///     (<see cref="Machine.ReadsRegistry" />).
/// </summary>
public sealed class WindowsUninstallRegistry : IUninstallRegistry
{
    private const string Uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

    public string? DisplayVersion(string keyName)
    {
        if (!OperatingSystem.IsWindows() || !Machine.Current.ReadsRegistry) return null;

        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            try
            {
                using var key = hive.OpenSubKey(Uninstall + keyName);
                if (key?.GetValue("DisplayVersion") is string version) return version;
            }
            catch (Exception error) when (error is SecurityException or UnauthorizedAccessException or IOException)
            {
                // Unreadable entry: try the next hive.
            }

        return null;
    }
}