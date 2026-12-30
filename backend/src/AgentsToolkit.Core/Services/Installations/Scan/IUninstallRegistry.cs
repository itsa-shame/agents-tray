namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>The version Windows' uninstall entries record for a package (WinGet writes one per package).</summary>
public interface IUninstallRegistry
{
    string? DisplayVersion(string keyName);
}