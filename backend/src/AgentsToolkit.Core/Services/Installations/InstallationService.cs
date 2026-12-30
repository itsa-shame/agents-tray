using System.Runtime.InteropServices;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations;

/// <summary>
///     The installations feature wired to this machine, shared by the app and the CLI: the scanner with the cached
///     <c>--version</c> probe and WinGet's registry entries, the feeds, the update freeze over Claude's settings, every
///     Codex folder and the user's environment, and the tools a change runs. What is particular to an agent comes from
///     the agent (<see cref="IAgent.Installation" />).
/// </summary>
public sealed class InstallationService : IInstallationService
{
    public InstallEnvironment Environment { get; }

    public string StagingDir => _paths.VersionStagingDir;

    public AgyBinarySwap AgySwap { get; }

    public VersionsSnapshot? Last { get; private set; }

    private readonly IAgentsService _agents;
    private readonly VersionFeeds _feeds;
    private readonly UpdateFreeze _freeze;
    private readonly HostOs _os;
    private readonly AppPaths _paths;
    private readonly object _scanLock = new();
    private readonly InstallScanner _scanner;

    public InstallationService(IAgentsService agents, AppPaths paths, Func<IReadOnlyList<Account>> accounts,
        IHttpText http)
    {
        _agents = agents;
        _paths = paths;
        _os = Host.Current;
        Environment = InstallEnvironment.Default(paths.AgyBackupsDir);
        _scanner = new InstallScanner(Environment,
            new CachedVersionProbe(new ProcessCommandRunner(TimeSpan.FromSeconds(10)), paths.VersionProbesFile),
            new WindowsUninstallRegistry());
        _feeds = new VersionFeeds(http, paths.VersionFeedsFile, _os, RuntimeInformation.OSArchitecture, IsMusl(),
            () => DateTimeOffset.UtcNow);
        _freeze = new UpdateFreeze(agents.Claude.Paths.SettingsFile, () => CodexHomes(accounts()),
            UserEnvironments.For(_os, Host.HomeDirectory()),
            () => DateTime.Now, () => ClaudeHomes(accounts()));
        AgySwap = new AgyBinarySwap(paths.AgyBackupsDir, _os);
    }

    public AgentInstalls Scan(AgentKind agent)
    {
        lock (_scanLock)
        {
            return _scanner.Scan(_agents.Find(agent));
        }
    }

    public VersionsSnapshot Snapshot()
    {
        lock (_scanLock)
        {
            var installs = _agents.All.Select(_scanner.Scan).ToList();
            var freezes = AgentKinds.All.ToDictionary(agent => agent, _freeze.State);
            Last = new VersionsSnapshot(installs, freezes);
            return Last;
        }
    }

    public AgentFeed? CachedFeed(AgentKind agent)
    {
        return _feeds.Cached(agent);
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        return _feeds.GetAsync(_agents.Find(agent), refresh, cancel);
    }

    public Task<AgyBuild?> AgyBuildAsync(string version, CancellationToken cancel)
    {
        return _feeds.AgyBuildAsync(version, cancel);
    }

    public IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent)
    {
        return InstallPlans.Methods(_agents.Find(agent).Installation, _os);
    }

    public SwitchPlan PlanInstall(AgentKind agent, InstallMethod method)
    {
        return InstallPlans.For(_agents.Find(agent).Installation, method, _os, tool => FindTool(tool, null));
    }

    public SwitchPlan PlanSwitch(AgentInstall install, string version)
    {
        return SwitchPlans.For(install, version, _os, tool => FindTool(tool, install.Executable));
    }

    public SwitchPlan PlanUninstall(AgentInstall install)
    {
        return UninstallPlans.For(install, Environment, tool => FindTool(tool, install.Executable));
    }

    public FreezeState FreezeOf(AgentKind agent)
    {
        return _freeze.State(agent);
    }

    public void SetFreeze(AgentKind agent, bool frozen)
    {
        _freeze.Set(agent, frozen);
    }

    public void FollowFreeze(AgentKind agent, string folder)
    {
        _freeze.Follow(agent, folder);
    }

    /// <summary>The Claude subscriptions' own folders (a token subscription runs on the main one).</summary>
    private IReadOnlyList<string> ClaudeHomes(IReadOnlyList<Account> accounts)
    {
        return accounts.Where(account => account is { Agent: AgentKind.Claude, HasFolder: true })
            .Select(account => _paths.FolderFor(AgentKind.Claude, account.Id))
            .ToList();
    }

    /// <summary>The main Codex folder and every Codex subscription's.</summary>
    private IReadOnlyList<string> CodexHomes(IReadOnlyList<Account> accounts)
    {
        return
        [
            _agents.Codex.Paths.Home, .. accounts.Where(account => account.Agent == AgentKind.Codex && !account.IsMain)
                .Select(account => _paths.CodexHomeFor(account.Id))
        ];
    }

    /// <summary>
    ///     A tool a change runs (npm, bun, winget): beside the install first (npm next to node), then PATH and the usual
    ///     folders.
    /// </summary>
    private string? FindTool(string tool, string? near)
    {
        return ToolFinder.Find(Environment, tool, near);
    }

    private static bool IsMusl()
    {
        try
        {
            return OperatingSystem.IsLinux() && Directory.Exists("/lib") &&
                   Directory.EnumerateFiles("/lib", "ld-musl-*").Any();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}