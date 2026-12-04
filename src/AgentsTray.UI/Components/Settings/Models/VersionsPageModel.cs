using AgentsTray.Core.Services.Installations.Models;

namespace AgentsTray.UI.Components.Settings.Models;

/// <summary>The page built: rows, the versions to pick from, the picked one, the rest.</summary>
public sealed record VersionsPageModel(
    IReadOnlyList<InstallLine> Lines,
    IReadOnlyList<VersionChoice> Choices,
    string? Target,
    AgentInstall? Tray,
    AgentInstall? Selected,
    VersionsPageView View)
{
    /// <summary>The methods an agent without installs can be installed with; empty while it has one.</summary>
    public IReadOnlyList<InstallOption> InstallOptions { get; init; } = [];

    /// <summary>The method "Install…" runs (null while the agent has an install).</summary>
    public InstallMethod? InstallMethod { get; init; }
}