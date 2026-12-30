using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>An install to start: the methods offered, the picked one, whether it can run, and what it runs or why not.</summary>
public sealed record InstallPick(IReadOnlyList<InstallOption> Options, InstallMethod? Method, bool CanInstall, string Help)
{
    public static readonly InstallPick None = new([], null, false, "");
}
