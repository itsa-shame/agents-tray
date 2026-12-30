using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Installations;

/// <summary>
///     One install of an agent: how it was installed, the file the tray would run, its version (null when unknown), the
///     versions kept on disk next to it (Claude's versions folder, Codex's releases, the app's Antigravity backups) and
///     its
///     package id (npm package, Homebrew cask or WinGet id).
/// </summary>
public sealed record AgentInstall(AgentKind Agent, InstallMethod Method, string Executable, string? Version)
{
    public IReadOnlyList<string> KeptVersions { get; init; } = [];

    public string? PackageId { get; init; }

    /// <summary>The machine the install is on; null = this computer.</summary>
    public string? MachineId { get; init; }

    /// <summary>Who updates it: Codex never replaces itself; Claude and agy do unless they came from a package manager.</summary>
    public UpdateOwner Updates => (Agent, Method) switch
    {
        (_, InstallMethod.Homebrew or InstallMethod.WinGet or InstallMethod.SystemPackage) =>
            UpdateOwner.PackageManager,
        (AgentKind.Codex, _) => UpdateOwner.User,
        (_, InstallMethod.Other) => UpdateOwner.User,
        _ => UpdateOwner.Agent
    };
}