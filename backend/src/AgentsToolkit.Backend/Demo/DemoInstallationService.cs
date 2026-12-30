using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Backend.Demo;

/// <summary>
///     The versions page for screenshots: made-up installs and lists (<see cref="DemoVersions" />); nothing is scanned,
///     fetched or written. The plans are the real ones, with every tool taken as found.
/// </summary>
public sealed class DemoInstallationService(
    IAgentsService agents,
    HostOs os,
    VersionsSnapshot snapshot,
    Func<AgentKind, AgentFeed> feed,
    InstallEnvironment environment) : IInstallationService
{
    public InstallEnvironment Environment => environment;

    public string StagingDir => throw new NotSupportedException("Screenshots download nothing.");

    public AgyBinarySwap AgySwap => throw new NotSupportedException("Screenshots swap nothing.");

    public VersionsSnapshot Last => snapshot;

    public AgentInstalls Scan(AgentKind agent)
    {
        return snapshot.For(agent);
    }

    public VersionsSnapshot Snapshot()
    {
        return snapshot;
    }

    public AgentFeed? CachedFeed(AgentKind agent)
    {
        return feed(agent);
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        return Task.FromResult(feed(agent));
    }

    public Task<AgyBuild?> AgyBuildAsync(string version, CancellationToken cancel)
    {
        return Task.FromResult<AgyBuild?>(null);
    }

    public IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent)
    {
        return InstallPlans.Methods(agents.Find(agent).Installation, os);
    }

    public SwitchPlan PlanInstall(AgentKind agent, InstallMethod method)
    {
        return InstallPlans.For(agents.Find(agent).Installation, method, os, tool => tool);
    }

    public SwitchPlan PlanSwitch(AgentInstall install, string version)
    {
        return SwitchPlans.For(install, version, os, tool => tool);
    }

    public SwitchPlan PlanUninstall(AgentInstall install)
    {
        return UninstallPlans.For(install, environment, tool => tool);
    }

    public FreezeState FreezeOf(AgentKind agent)
    {
        return snapshot.FreezeOf(agent);
    }

    public void SetFreeze(AgentKind agent, bool frozen)
    {
        // Screenshots write nothing.
    }

    public void FollowFreeze(AgentKind agent, string folder)
    {
        // Screenshots write nothing.
    }
}