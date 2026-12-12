using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Tests.Machines;

/// <summary>
///     The made-up backend answering as a server's backend would for stage R5: its Codex session runs in the tray's tmux
///     under <paramref name="launch" /> (a server names that from the session's runner), and it makes folders' copies
///     under <see cref="Projects" />, keeping the names it was asked for.
/// </summary>
internal sealed class ServerLike(IBackend inner, string launch) : IBackend
{
    public const string Projects = "/home/agents-tray/projects/";

    public IBackendState State => inner.State;
    public IMachinesApi Machines => inner.Machines;
    public ISessionsApi Sessions { get; } = new Launched(inner.Sessions, launch);
    public ISubscriptionsApi Subscriptions => inner.Subscriptions;
    public ISettingsApi Settings => inner.Settings;
    public IInstallationsApi Installations => inner.Installations;
    public ILaunchApi Launch { get; } = new Copies(inner.Launch);
    public IFoldersApi Folders => inner.Folders;

    private sealed class Launched(ISessionsApi sessions, string launch) : ISessionsApi
    {
        public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
        {
            var scan = await sessions.ScanAsync(query, cancel);
            return scan with
            {
                Sessions = scan.Sessions
                    .Select(session => session.Agent == AgentKind.Codex ? session with { Launch = launch } : session)
                    .ToList()
            };
        }

        public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
            CancellationToken cancel = default) => sessions.HistoryAsync(excludeIds, max, cancel);

        public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default) =>
            sessions.RecentFoldersAsync(max, cancel);

        public Task<SessionFocusOutcome> FocusAsync(string? machineId, int pid, CancellationToken cancel = default) =>
            sessions.FocusAsync(machineId, pid, cancel);

        public Task<SessionStopOutcome> StopAsync(SessionStop stop) => sessions.StopAsync(stop);

        public Task<LaunchOutcome> AttachAsync(string? machineId, int pid) => sessions.AttachAsync(machineId, pid);
    }

    private sealed class Copies(ILaunchApi launch) : ILaunchApi
    {
        public event EventHandler<ScriptFailure>? ScriptFailed
        {
            add => launch.ScriptFailed += value;
            remove => launch.ScriptFailed -= value;
        }

        public event EventHandler<HelperSilence>? HelperSilent
        {
            add => launch.HelperSilent += value;
            remove => launch.HelperSilent -= value;
        }

        public event EventHandler<LaunchSettled>? LaunchSettled
        {
            add => launch.LaunchSettled += value;
            remove => launch.LaunchSettled -= value;
        }

        public Task<LaunchOutcome> LaunchAsync(LaunchRequest request) => launch.LaunchAsync(request);
        public Task<LaunchOutcome> SetupTokenAsync(string? machineId) => launch.SetupTokenAsync(machineId);

        public Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method) =>
            launch.InstallAsync(machineId, agent, method);

        public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version) => launch.SwitchAsync(install, version);
        public Task<LaunchOutcome> UninstallAsync(AgentInstall install) => launch.UninstallAsync(install);
        public Task<LaunchOutcome> OpenFolderAsync(string folder) => launch.OpenFolderAsync(folder);
        public Task<LaunchOutcome> OpenDataFolderAsync() => launch.OpenDataFolderAsync();
        public Task<string> AutomaticTerminalAsync() => launch.AutomaticTerminalAsync();
        public Task<bool> CancelAsync(string id) => launch.CancelAsync(id);
        public Task<LaunchAppsSnapshot> AppsAsync(bool fresh) => launch.AppsAsync(fresh);
        public Task<HelperInstallOutcome> InstallHelperAsync(string appId) => launch.InstallHelperAsync(appId);
        public Task<LaunchCommand> SetupTokenCommandAsync() => launch.SetupTokenCommandAsync();

        public Task<LaunchCommand> SignInCommandAsync(AgentKind agent, string accountId) =>
            launch.SignInCommandAsync(agent, accountId);

        public Task<LaunchCommand> InstallCommandAsync(AgentKind agent, InstallMethod method) =>
            launch.InstallCommandAsync(agent, method);

        public Task<LaunchCommand> SwitchCommandAsync(AgentInstall install, string version) =>
            launch.SwitchCommandAsync(install, version);

        public Task<LaunchCommand> UninstallCommandAsync(AgentInstall install) => launch.UninstallCommandAsync(install);

        public Task<string> PrepareFolderAsync(string name) => Task.FromResult(Projects + name);
    }
}
