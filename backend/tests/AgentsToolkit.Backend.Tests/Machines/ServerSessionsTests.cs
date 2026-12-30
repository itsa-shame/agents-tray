using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Backend.Memory;
using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Sessions;
using AgentsToolkit.Backend.Demo;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>
///     Stage R5 in the local backend: a server's session in the tray's tmux is detached until a local runner shows it, its
///     focus goes to that runner, an agent there starts through the folder's copy and a local terminal, and a detached one
///     gets a terminal attached again; a server's backend names a session's launch from its runner.
/// </summary>
public sealed class ServerSessionsTests : IAsyncLifetime, IDisposable
{
    private const string Launch = "0123456789abcdef0123456789abcdef";

    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null), "0.10.0+1111111");

    private static readonly SessionsQuery Query = new(false, 0, 0);

    private readonly RecordingLaunches _launches = new();
    private readonly MachineHosts _hosts;
    private readonly MachineLinks _links;
    private readonly MachineRouter _router;
    private readonly RunnerActions _runnerActions;
    private readonly AppPaths _paths;
    private readonly RunnerRegistry _registry = new(_ => null);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-r5-sessions-" + Guid.NewGuid().ToString("N"));
    private readonly FakeServers _servers = new();
    private readonly PlayedLaunches _played = new();
    private readonly RecordingSettings _settings = new();
    private readonly SessionsApi _sessions;
    private readonly AppState _state;
    private readonly ServerLaunches _serverLaunches;
    private readonly LaunchWatch _watch = new(Host.Current, TimeProvider.System, NullLogger<LaunchWatch>.Instance);

    public ServerSessionsTests()
    {
        _paths = new AppPaths(Path.Combine(_root, "data"));
        _state = new AppState(_paths, AppConfig.Defaults("/home/user"), AccountsState.Initial(DateTimeOffset.UnixEpoch),
            new UnsavedSettingsStore());
        _links = new MachineLinks(_state, _servers, TimeProvider.System, NullLoggerFactory.Instance);
        _router = new MachineRouter(() => _state.Config.Machines, _links);
        _runnerActions = new RunnerActions(_registry, _launches, () => StopAction.CloseTab, NullLogger<RunnerActions>.Instance);
        _serverLaunches = new ServerLaunches(_router, _links, _state, _launches, new IdeLaunchPasses(_paths), _watch,
            new NoFolderSync(_state), NullLogger<ServerLaunches>.Instance);
        var local = new DemoData(Host.Current, DateTimeOffset.UtcNow);
        _hosts = new MachineHosts(TestMachines.Scanning(local, _registry), _router);
        _sessions = new SessionsApi(local, _registry, _runnerActions, _hosts, _router,
            _links, TimeProvider.System, _serverLaunches);
    }

    public async Task InitializeAsync()
    {
        _servers.SessionLaunches[Build.Id] = Launch;
        _servers.Launches[Build.Id] = _played;
        _servers.Settings[Build.Id] = _settings;
        _state.UpdateConfig(_state.Config with { Machines = _state.Config.Machines.With(Build) });
        _links.Start();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (_links.Find(Build.Id)?.State.IsConnected != true && DateTime.UtcNow < deadline) await Task.Delay(20);
    }

    public async Task DisposeAsync()
    {
        await _links.DisposeAsync();
        _watch.Dispose();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public async Task A_server_s_session_in_tmux_is_detached_until_a_local_runner_shows_it()
    {
        var session = await ServerSessionAsync();
        Assert.True(session.IsDetached);
        Assert.Equal(Launch, session.Launch);

        _registry.Attach(new RpcConnection(new MemoryStream()), LocalRunner([RunnerProtocol.CanStop]));
        var scan = await _sessions.ScanAsync(Query);

        Assert.Null(scan.Sessions.Single(s => s.MachineId == Build.Id && s.Launch is not null).Detached);
        Assert.All(scan.Sessions.Where(s => s.MachineId is null), local => Assert.Null(local.Detached));
    }

    [Fact]
    public async Task Focus_of_a_server_s_session_names_the_local_runner_that_shows_it_when_it_cannot_select_it()
    {
        var session = await ServerSessionAsync();
        Assert.Equal(SessionFocusOutcome.NotHandled, await _sessions.FocusAsync(Build.Id, session.Pid));

        _registry.Attach(new RpcConnection(new MemoryStream()), LocalRunner([RunnerProtocol.CanStop]));
        var outcome = await _sessions.FocusAsync(Build.Id, session.Pid);

        Assert.False(outcome.Handled);
        Assert.Equal(52_010, outcome.LocalPid);
    }

    [Fact]
    public async Task A_folder_without_a_copy_there_is_answered_with_its_review_and_nothing_opens()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "My Site")).FullName;
        var request = new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id };

        var outcome = Assert.IsType<LaunchOutcome.FolderNotMapped>(await _serverLaunches.LaunchAsync(request));

        Assert.Equal(folder, outcome.Review.LocalFolder);
        Assert.Equal(Build.Id, outcome.Review.MachineId);
        Assert.Empty(_launches.OnServer);
        Assert.True(_state.Config.FolderMappings.IsEmpty);
    }

    [Fact]
    public async Task A_new_agent_on_a_server_opens_the_local_runner_here_in_the_mapping_s_copy()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "My Site")).FullName;
        var copy = ServerLike.Projects + ServerFolders.NameFor(folder, !OperatingSystem.IsLinux());
        _state.UpdateConfig(_state.Config with
        {
            FolderMappings = _state.Config.FolderMappings.With(new FolderMapping(Build.Id, folder, copy))
        });
        var request = new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id };

        var first = Assert.IsType<LaunchOutcome.Started>(await _serverLaunches.LaunchAsync(request));
        var second = Assert.IsType<LaunchOutcome.Started>(await _serverLaunches.LaunchAsync(request));

        Assert.Equal(2, _launches.OnServer.Count);
        Assert.All(_launches.OnServer, launch => Assert.Equal(copy, launch.Server.ServerFolder));
        Assert.Equal(first.LaunchId, _launches.OnServer[0].Server.LaunchId);
        Assert.NotEqual(first.LaunchId, second.LaunchId);
        Assert.True(File.Exists(Path.Combine(_paths.IdeLaunchesDir, first.LaunchId!)));
    }

    [Fact]
    public async Task An_agent_s_session_is_made_on_the_server_in_the_copy_and_a_terminal_here_attaches_to_it()
    {
        var (folder, copy) = MappedFolder();
        var request = new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id };

        var opened = await _serverLaunches.OpenSessionAsync(request, "Fix it", false);

        Assert.Equal((new LaunchOutcome.Started(PlayedLaunches.Ticket), PromptOutcome.Typed),
            ((LaunchOutcome.Started)opened.Launch, opened.Prompt));
        Assert.Null(opened.Ticket);
        var (asked, prompt) = Assert.Single(_played.Opened);
        Assert.Equal((copy, null, "Fix it"), (asked.Folder, asked.MachineId, prompt));
        var (here, server) = Assert.Single(_launches.OnServer);
        Assert.Equal((folder, PlayedLaunches.Ticket, false), (here.Folder, server.LaunchId, server.IsNew));
    }

    [Fact]
    public async Task A_prompt_to_send_is_sent_on_the_server()
    {
        var request = new LaunchRequest(MappedFolder().Folder, AccountsState.MainId, null) { MachineId = Build.Id };

        await _serverLaunches.OpenSessionAsync(request, "Fix it", true);

        Assert.Equal("send", _played.Asked[0]);
    }

    [Fact]
    public async Task A_session_whose_terminal_does_not_open_here_stays_on_the_server_with_its_prompt()
    {
        _launches.Answer = new LaunchOutcome.AppMissing("rider");
        var request = new LaunchRequest(MappedFolder().Folder, AccountsState.MainId, null) { MachineId = Build.Id };

        var opened = await _serverLaunches.OpenSessionAsync(request, "Fix it", false);

        Assert.Equal((new LaunchOutcome.Started(PlayedLaunches.Ticket), PromptOutcome.Typed),
            ((LaunchOutcome.Started)opened.Launch, opened.Prompt));
    }

    [Fact]
    public async Task A_folder_without_a_copy_gets_no_session_and_no_run()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "New Site")).FullName;
        var request = new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id };

        Assert.IsType<LaunchOutcome.FolderNotMapped>((await _serverLaunches.OpenSessionAsync(request, "Fix it", false)).Launch);
        var error = await Assert.ThrowsAsync<BackendException>(() => _serverLaunches.RunHeadlessAsync(request, "PING"));

        Assert.Contains("no copy on that server yet", error.Message, StringComparison.Ordinal);
        Assert.Empty(_played.Opened);
    }

    [Fact]
    public async Task A_headless_run_goes_to_the_copy_and_no_process_of_this_computer_is_named()
    {
        var (folder, copy) = MappedFolder();

        var run = await _serverLaunches.RunHeadlessAsync(
            new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id }, "PING");

        Assert.Equal(PlayedLaunches.RunId, run.Id);
        Assert.Equal(copy, Assert.Single(_played.Opened).Request.Folder);
        Assert.Equal(["run for 0"], _played.Asked);
    }

    [Fact]
    public async Task A_prompt_not_typed_on_the_server_is_told_here_with_the_server_s_name()
    {
        var told = new TaskCompletionSource<UntypedPrompt>(TaskCreationOptions.RunContinuationsAsynchronously);
        _links.PromptNotTyped += (_, untyped) => told.TrySetResult(untyped);

        _played.Tell(new UntypedPrompt(AgentKind.Claude, "main", "/p", PromptOutcome.NotTyped, "Fix it"));

        Assert.Equal(Build.Id, (await told.Task.WaitAsync(TimeSpan.FromSeconds(10))).MachineId);
    }

    [Fact]
    public async Task A_server_follows_what_this_computer_s_tokens_allow()
    {
        var access = new ServerAccess();
        access.Give(Build.Id, "a", ServerAccessAnswer.Nothing with { AgentSessions = true });
        var follow = new ServerAgentSessions(_links, _state, access, NullLogger<ServerAgentSessions>.Instance);

        _state.UpdateConfig(_state.Config with { AgentTokens = Tokens(new AgentSessions(true, false, true)) });
        follow.Start();
        _state.UpdateConfig(_state.Config with { TerminalApp = "kitty" });
        await ToldAsync(1);
        _state.UpdateConfig(_state.Config with { AgentTokens = AgentTokens.None });
        await ToldAsync(2);
        _servers.Drop(Build.Id);
        await ToldAsync(3);

        Assert.Equal([new AgentSessions(true, false, true), AgentSessions.None, AgentSessions.None], _settings.Allowed);
    }

    [Fact]
    public async Task A_server_the_user_let_have_nothing_is_told_that_its_agents_may_do_nothing()
    {
        var access = new ServerAccess();
        _state.UpdateConfig(_state.Config with { AgentTokens = Tokens(new AgentSessions(true, true)) });

        new ServerAgentSessions(_links, _state, access, NullLogger<ServerAgentSessions>.Instance).Start();
        await ToldAsync(1);
        access.Give(Build.Id, "a", ServerAccessAnswer.Nothing with { AgentSessions = true });
        await ToldAsync(2);
        access.TakeBack(Build.Id, "a");
        await ToldAsync(3);

        Assert.Equal([AgentSessions.None, new AgentSessions(true, true), AgentSessions.None], _settings.Allowed);
    }

    [Fact]
    public void The_toolkit_and_the_way_to_the_memory_reach_only_a_server_that_was_let_have_them()
    {
        var access = new ServerAccess();
        var kit = new ServerToolkitFolders(_links, () => "11111111111111111111111111111111", access,
            NullLogger<ServerToolkitFolders>.Instance);
        var memory = new MemoryFiles(_paths.MemoryDir, MemoryRelease.ForThisComputer()!);
        Directory.CreateDirectory(Path.GetDirectoryName(memory.ConfigFile)!);
        File.WriteAllText(memory.ConfigFile, "bind = \"127.0.0.1:24680\"\n");
        _state.UpdateConfig(_state.Config with { SharedMemory = true, SharedToolkit = true });
        var forwards = new MemoryForwards(_state, memory, new MemoryServersFile(Path.Combine(_root, "servers.json")), access);

        Assert.Empty(kit.Connected());
        Assert.False(kit.Allows(Build.Id));
        Assert.Null(forwards.For(Build.Id));

        access.Give(Build.Id, "a", new ServerAccessAnswer(["docs"], false, true, false));

        Assert.True(kit.Allows(Build.Id));
        Assert.NotNull(forwards.For(Build.Id));
    }

    [Fact]
    public async Task A_launch_asks_what_the_server_may_have_and_starts_only_with_the_answer()
    {
        var access = new ServerAccess();
        _state.UpdateConfig(_state.Config with { SharedMemory = true, AgentTokens = Tokens(new AgentSessions(true, false)) });
        using var toolkit = TestToolkits.Empty(_state, _root);
        var launches = new ServerLaunches(new MachineRouter(() => _state.Config.Machines, _links), _links, _state,
            _launches, new IdeLaunchPasses(_paths), _watch, new NoFolderSync(_state), NullLogger<ServerLaunches>.Instance,
            new ServerAccessDesk(access, _state, toolkit));
        var request = new LaunchRequest(MappedFolder().Folder, AccountsState.MainId, null) { MachineId = Build.Id };
        var answer = ServerAccessAnswer.Nothing with { Memory = true };

        var asked = Assert.IsType<LaunchOutcome.AccessNotGiven>(await launches.LaunchAsync(request));
        Assert.Empty(_launches.OnServer);
        Assert.Equal(ServerAccessAnswer.Nothing, asked.Offer.Last);
        Assert.Equal((true, true, 0), (asked.Offer.Memory, asked.Offer.AgentSessions, asked.Offer.Guides));

        Assert.IsType<LaunchOutcome.Started>(await launches.LaunchAsync(request with { Access = answer }));
        Assert.Equal(answer, access.Of(Build.Id));
        var again = Assert.IsType<LaunchOutcome.AccessNotGiven>(await launches.LaunchAsync(request));
        Assert.Equal(answer, again.Offer.Last);

        // Another agent's session: nobody is asked, and nothing is added to what the server has.
        await launches.OpenSessionAsync(request, "Fix it", false);
        Assert.Equal(answer, access.Of(Build.Id));
    }

    [Fact]
    public async Task A_launch_that_does_not_start_takes_back_what_it_was_given()
    {
        var access = new ServerAccess();
        _state.UpdateConfig(_state.Config with { SharedMemory = true });
        using var toolkit = TestToolkits.Empty(_state, _root);
        _launches.Answer = new LaunchOutcome.AppMissing("rider");
        var launches = new ServerLaunches(new MachineRouter(() => _state.Config.Machines, _links), _links, _state,
            _launches, new IdeLaunchPasses(_paths), _watch, new NoFolderSync(_state), NullLogger<ServerLaunches>.Instance,
            new ServerAccessDesk(access, _state, toolkit));

        await launches.LaunchAsync(new LaunchRequest(MappedFolder().Folder, AccountsState.MainId, null)
            { MachineId = Build.Id, Access = ServerAccessAnswer.Nothing with { Memory = true } });

        Assert.Equal(ServerAccessAnswer.Nothing, access.Of(Build.Id));
    }

    [Fact]
    public async Task What_a_session_was_given_goes_when_the_server_does_not_answer_with_it_any_more()
    {
        var access = new ServerAccess(settled: TimeSpan.FromSeconds(1));
        var sessions = new SessionsApi(new DemoData(Host.Current, DateTimeOffset.UtcNow), _registry, _runnerActions,
            _hosts, _router, _links, TimeProvider.System, _serverLaunches, null, access);
        access.Give(Build.Id, Launch, ServerAccessAnswer.Nothing with { Memory = true });
        await ServerSessionAsync();
        await sessions.ScanAsync(Query);
        // The next link's server runs another session.
        _servers.SessionLaunches[Build.Id] = "ffffffffffffffffffffffffffffffff";
        _servers.Drop(Build.Id);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (access.Of(Build.Id).Memory && DateTime.UtcNow < deadline)
        {
            await sessions.ScanAsync(Query);
            await Task.Delay(200);
        }

        Assert.Equal(ServerAccessAnswer.Nothing, access.Of(Build.Id));
    }

    private async Task ToldAsync(int times)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (_settings.Allowed.Count < times && DateTime.UtcNow < deadline) await Task.Delay(20);
    }

    /// <summary>A folder here with its copy on the server.</summary>
    private (string Folder, string Copy) MappedFolder()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "My Site")).FullName;
        var copy = ServerLike.Projects + ServerFolders.NameFor(folder, !OperatingSystem.IsLinux());
        _state.UpdateConfig(_state.Config with
        {
            FolderMappings = _state.Config.FolderMappings.With(new FolderMapping(Build.Id, folder, copy))
        });
        return (folder, copy);
    }

    [Fact]
    public async Task A_launch_cancelled_while_its_folder_is_copied_opens_nothing_and_drops_the_unfinished_copy()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "Big Site")).FullName;
        var copying = new CopyingFolders();
        var launches = new ServerLaunches(new MachineRouter(() => _state.Config.Machines, _links), _links, _state,
            _launches, new IdeLaunchPasses(_paths), _watch, copying, NullLogger<ServerLaunches>.Instance);
        using var cancel = new CancellationTokenSource();
        var request = new LaunchRequest(folder, AccountsState.MainId, null) { MachineId = Build.Id };

        var launch = launches.LaunchAsync(request, cancel.Token);
        await copying.Waiting.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await cancel.CancelAsync();
        var error = await Assert.ThrowsAsync<BackendException>(() => launch);

        Assert.Equal(BackendErrorCode.Failed, error.Code);
        Assert.Equal(ServerLaunches.CancelledMessage, error.Message);
        Assert.Equal([(Build.Id, folder)], copying.Dropped);
        Assert.Empty(_launches.OnServer);
    }

    [Fact]
    public async Task Nothing_opens_for_a_server_that_is_not_set_up_or_a_folder_that_is_not_here()
    {
        var unknown = await Assert.ThrowsAsync<BackendException>(() => _serverLaunches.LaunchAsync(
            new LaunchRequest(_root, AccountsState.MainId, null) { MachineId = "nowhere" }));
        var missing = await _serverLaunches.LaunchAsync(
            new LaunchRequest(Path.Combine(_root, "gone"), AccountsState.MainId, null) { MachineId = Build.Id });

        Assert.Equal(BackendErrorCode.MachineUnavailable, unknown.Code);
        Assert.IsType<LaunchOutcome.FolderMissing>(missing);
        Assert.Empty(_launches.OnServer);
        Assert.True(_state.Config.FolderMappings.IsEmpty);
    }

    [Fact]
    public async Task A_detached_session_gets_a_terminal_attached_again_in_its_folder_s_mapping()
    {
        var session = await ServerSessionAsync();
        var folder = Directory.CreateDirectory(Path.Combine(_root, "importer")).FullName;
        _state.UpdateConfig(_state.Config with
        {
            FolderMappings = _state.Config.FolderMappings.With(new FolderMapping(Build.Id, folder, session.Cwd))
        });

        var outcome = await _sessions.AttachAsync(Build.Id, session.Pid);

        Assert.Equal(new LaunchOutcome.Started(Launch), outcome);
        var (request, server) = Assert.Single(_launches.OnServer);
        Assert.Equal(new ServerRunOf(Build.Id, Launch, null), new ServerRunOf(server.MachineId, server.LaunchId, server.ServerFolder));
        Assert.Equal(folder, request.Folder);
        Assert.Equal(AgentKind.Codex, request.Agent);
        Assert.Equal(Build.Id, request.MachineId);
    }

    [Fact]
    public async Task Only_a_server_s_session_the_tray_started_can_be_attached()
    {
        await ServerSessionAsync();
        var claude = _links.Find(Build.Id)!.Data.Scan!.Sessions.First(s => s.Launch is null);

        var foreign = await Assert.ThrowsAsync<BackendException>(() => _sessions.AttachAsync(Build.Id, claude.Pid));
        var local = await Assert.ThrowsAsync<BackendException>(() => _sessions.AttachAsync(null, claude.Pid));

        Assert.Equal(BackendErrorCode.InvalidArgument, foreign.Code);
        Assert.Equal(BackendErrorCode.InvalidArgument, local.Code);
        Assert.Empty(_launches.OnServer);
    }

    [Fact]
    public async Task A_machine_names_a_session_s_launch_from_the_runner_above_it()
    {
        var registry = new RunnerRegistry(pid => pid == 41_001 ? 500 : null);
        registry.Attach(new RpcConnection(new MemoryStream()),
            new RunnerAttach(RunnerProtocol.Version, 500, 41_001, AgentKind.Claude, "main", "/home/agents-toolkit/projects/x",
                [RunnerProtocol.CanStop], DateTimeOffset.UnixEpoch, ServerLaunch: Launch));
        var onServer = TestMachines.Scanning(new DemoData(Host.Current, DateTimeOffset.UtcNow), registry);

        var scan = await onServer.Scans.ScanAsync(Query, CancellationToken.None);

        Assert.Equal(Launch, scan.Sessions.Single(s => s.Pid == 41_001).Launch);
        Assert.All(scan.Sessions.Where(s => s.Pid != 41_001), session => Assert.Null(session.Launch));
        Assert.All(scan.Sessions, session => Assert.Null(session.Detached));
    }

    /// <summary>The server's Codex session as a scan here shows it (after its first read).</summary>
    private async Task<ActiveSession> ServerSessionAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var scan = await _sessions.ScanAsync(Query);
            if (scan.Sessions.FirstOrDefault(s => s.MachineId == Build.Id && s.Launch is not null) is { } session)
                return session;

            await Task.Delay(50);
        }

        throw new TimeoutException("The server's session did not come.");
    }

    /// <summary>A folder whose first copy never ends: the launch waits until it is cancelled.</summary>
    private sealed class CopyingFolders : IFolderSync
    {
        public TaskCompletionSource Waiting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<(string, string)> Dropped { get; } = [];

        public async Task<FolderMapping?> ReadyAsync(string machineId, string localFolder, CancellationToken cancel)
        {
            Waiting.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
            return null;
        }

        public Task<FolderReview> ReviewAsync(string machineId, string localFolder, CancellationToken cancel)
        {
            return Task.FromResult(new FolderReview(machineId, localFolder, false));
        }

        public Task<bool> DropUnfinishedAsync(string machineId, string localFolder)
        {
            Dropped.Add((machineId, localFolder));
            return Task.FromResult(true);
        }
    }

    private static RunnerAttach LocalRunner(IReadOnlyList<string> can)
    {
        return new RunnerAttach(RunnerProtocol.Version, 52_010, 52_011, AgentKind.Codex, "codex", "/home/user/importer",
            can, DateTimeOffset.UnixEpoch, Launch: Launch, Machine: Build.Id);
    }

    private static AgentTokens Tokens(AgentSessions allowed)
    {
        return new AgentTokens([new AgentToken("t1", "Work", allowed, ["main"])]);
    }

    private sealed record ServerRunOf(string Machine, string Launch, string? Folder);
}
