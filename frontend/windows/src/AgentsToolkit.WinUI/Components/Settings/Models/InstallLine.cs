namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>A row of the installs table.</summary>
public sealed record InstallLine(
    string Executable,
    string Method,
    string Version,
    bool IsTray,
    bool IsOnPath,
    bool IsSelected);