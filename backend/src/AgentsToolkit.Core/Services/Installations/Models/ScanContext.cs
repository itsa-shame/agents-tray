using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations.Models;

/// <summary>
///     One scan of one agent: the installs found so far and every path they own (a WinGet link and its package's exe, a
///     Homebrew link and its Caskroom binary), so PATH's matches that belong to one of them are not listed again. The
///     agent's <see cref="IAgentInstallation.Scan" /> adds its installs here.
/// </summary>
public sealed class ScanContext
{
    public InstallEnvironment Env { get; }

    public AgentKind Agent { get; }

    public IVersionProbe Probe { get; }

    public IUninstallRegistry Registry { get; }

    public IReadOnlyList<AgentInstall> Installs => _installs;

    public HostOs Os => Env.Os;

    /// <summary>The version of a package the agent runs beside its installs (Codex's app-server daemon); null for none.</summary>
    public string? DaemonVersion { get; set; }

    private readonly List<AgentInstall> _installs = [];
    private readonly List<string> _owned = [];

    internal ScanContext(InstallEnvironment env, AgentKind agent, IVersionProbe probe, IUninstallRegistry registry)
    {
        Env = env;
        Agent = agent;
        Probe = probe;
        Registry = registry;
    }

    public bool Owns(string path)
    {
        return _owned.Any(owned => AgentInstalls.SamePath(owned, path));
    }

    /// <summary>Adds an install unless its executable is taken; <paramref name="owned" /> are its other paths.</summary>
    public void Add(AgentInstall install, params IEnumerable<string?> owned)
    {
        if (Owns(install.Executable)) return;

        _installs.Add(install);
        _owned.Add(install.Executable);
        _owned.AddRange(owned.OfType<string>());
    }

    /// <summary>The version from files, else asked from the executable.</summary>
    public string? VersionOr(string? fromFiles, string executable)
    {
        return fromFiles ?? Probe.Version(Agent, executable);
    }
}