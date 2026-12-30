using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>
///     Finds every install of an agent that its official documentation describes (the agent's
///     <see cref="IAgentInstallation.Scan" />), reading versions from files where the installer leaves them; anything
///     else PATH runs for the agent's command is listed as <see cref="InstallMethod.Other" />. Not thread-safe: the probe
///     keeps a cache.
/// </summary>
public sealed class InstallScanner(InstallEnvironment env, IVersionProbe probe, IUninstallRegistry registry)
{
    public AgentInstalls Scan(IAgent agent)
    {
        var scan = new ScanContext(env, agent.Kind, probe, registry);
        var onPath = InstallFinders.OnPath(env, agent.CommandName);
        agent.Installation.Scan(scan);
        InstallFinders.OthersOnPath(scan, onPath);
        return new AgentInstalls(agent.Kind, scan.Installs, onPath.FirstOrDefault())
            { DaemonVersion = scan.DaemonVersion };
    }
}