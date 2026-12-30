using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations;

/// <summary>
///     The agents' installs and versions, for the versions page and the CLI's switch, install, uninstall and versions:
///     what is installed, which versions there are, the command each change takes, and the agents' update freeze.
/// </summary>
public interface IInstallationService
{
    /// <summary>The machine the installs are looked for on (an uninstall's paths are checked against it).</summary>
    InstallEnvironment Environment { get; }

    /// <summary>Where a downloaded Antigravity CLI build waits until it is swapped in.</summary>
    string StagingDir { get; }

    /// <summary>The Antigravity CLI's binary swap: backups and the swap itself.</summary>
    AgyBinarySwap AgySwap { get; }

    /// <summary>The newest <see cref="Snapshot" />; null before the first.</summary>
    VersionsSnapshot? Last { get; }

    /// <summary>Every install of the agent; scans never overlap (the version probe keeps a cache).</summary>
    AgentInstalls Scan(AgentKind agent);

    /// <summary>Every agent's installs and freeze state, in one scan.</summary>
    VersionsSnapshot Snapshot();

    /// <summary>What the feed cache holds for the agent, however old; null when nothing was fetched yet.</summary>
    AgentFeed? CachedFeed(AgentKind agent);

    /// <summary>The agent's versions: cached while fresh (unless <paramref name="refresh" />), else fetched.</summary>
    Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel);

    /// <summary>Where to download an Antigravity CLI version for this platform; null when no source has it.</summary>
    Task<AgyBuild?> AgyBuildAsync(string version, CancellationToken cancel);

    /// <summary>The methods an agent can be installed with here, its own installer first.</summary>
    IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent);

    SwitchPlan PlanInstall(AgentKind agent, InstallMethod method);

    SwitchPlan PlanSwitch(AgentInstall install, string version);

    SwitchPlan PlanUninstall(AgentInstall install);

    FreezeState FreezeOf(AgentKind agent);

    /// <summary>
    ///     Freezes or thaws the agent's own updates; throws <see cref="IOException" />,
    ///     <see cref="UnauthorizedAccessException" /> or <see cref="FormatException" />.
    /// </summary>
    void SetFreeze(AgentKind agent, bool frozen);

    /// <summary>
    ///     A subscription folder that just got items copied in takes the agent's freeze when its own folder has it
    ///     (<see cref="Freeze.UpdateFreeze.Follow" />); throws as <see cref="SetFreeze" /> does.
    /// </summary>
    void FollowFreeze(AgentKind agent, string folder);
}