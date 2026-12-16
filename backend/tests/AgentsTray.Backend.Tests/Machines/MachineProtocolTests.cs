using System.Reflection;
using AgentsTray.Backend.Tests.Machines;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Memory;
using AgentsTray.Domain.Sessions;
using AgentsTray.Domain.Transfer;
using AgentsTray.MachineHost;
using AgentsTray.MachineHost.Local;
using AgentsTray.MachineHost.Remote;
using AgentsTray.MachineHost.Rpc;
using AgentsTray.MachineHost.Runners;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Backend.Tests.Machines;

/// <summary>The machine protocol end to end: a made-up machine on a real local channel, asked through its proxy.</summary>
public sealed class MachineProtocolTests : IAsyncLifetime
{
    private const string Socket = "machine.sock";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-machine-" + Guid.NewGuid().ToString("N")[..8]);
    private IMachineHost _local = null!;
    private RemoteMachineHost _remote = null!;
    private MachineServer _server = null!;
    private Task _serving = Task.CompletedTask;

    public async Task InitializeAsync()
    {
        var backend = FakeServers.Demo();
        _local = (LocalMachineHost)backend.LocalMachine with { Commands = new NoCommands() };
        _server = new MachineServer(_local, backend.Runners, backend.RunnerActions,
            LocalTransports.For(_folder, Socket).Listen(), NullLogger<MachineServer>.Instance);
        _serving = _server.RunAsync();
        _remote = await RemoteMachineHost.ConnectAsync(Connect());
    }

    public async Task DisposeAsync()
    {
        await _remote.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void The_welcome_tells_the_protocol_the_build_and_the_state()
    {
        Assert.Equal(MachineProtocol.Version, _remote.Protocol);
        Assert.Equal(BackendBuild.Current, _remote.Build);
        Assert.Contains(_remote.State.Current.Accounts, account => account.Id == "work");
        Assert.Equal(_local.State.Current.Versions, _remote.State.Current.Versions);
    }

    [Fact]
    public void Every_method_of_the_protocol_is_served()
    {
        var declared = typeof(MachineProtocol).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Except([MachineProtocol.Hello, MachineProtocol.StateChanged])
            .Order(StringComparer.Ordinal);

        Assert.Equal(declared, MachineEndpoints.Of(_local).Names.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_scan_comes_back_whole_and_names_no_machine()
    {
        var query = new SessionsQuery(true, 5, 5);

        var here = await _local.Scans.ScanAsync(query, CancellationToken.None);
        var there = await _remote.Scans.ScanAsync(query, CancellationToken.None);

        Assert.NotEmpty(there.Sessions);
        Assert.Equal(here.Sessions.Select(session => session.Pid), there.Sessions.Select(session => session.Pid));
        Assert.Equal(here.Usage.Keys.Order(), there.Usage.Keys.Order());
        Assert.All(there.Sessions, session => Assert.Null(session.MachineId));
    }

    [Fact]
    public async Task The_parts_answer_through_the_channel()
    {
        var snapshot = await _remote.Installations.SnapshotAsync(CancellationToken.None);
        var methods = await _remote.Installations.InstallMethodsAsync(AgentKind.Claude);
        var seeds = await _remote.Subscriptions.SeedChoicesAsync(AgentKind.Codex);
        var history = await _remote.Scans.HistoryAsync([], 3, CancellationToken.None);

        Assert.NotEmpty(snapshot.Installs);
        Assert.NotEmpty(methods);
        Assert.NotNull(seeds);
        Assert.True(history.Count <= 3);
    }

    [Fact]
    public async Task A_change_is_answered_and_then_published_to_the_backend_that_reaches_the_machine()
    {
        var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _remote.State.Changed += (_, _) => published.TrySetResult();

        var renamed = await _remote.Subscriptions.RenameAsync("work", "Office");
        await published.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(renamed.IsOk);
        Assert.Equal("Office", _remote.State.Current.Accounts.Single(account => account.Id == "work").Name);
    }

    [Fact]
    public async Task The_master_and_a_sync_go_through_the_channel()
    {
        var master = await _remote.Subscriptions.SetMasterAsync(AccountsState.MainId);
        var refused = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Subscriptions.SyncPreviewAsync(AccountsState.MainId, SyncDirection.ToMaster,
                [new SeedItem("claude-rules", "rules", true)]));

        Assert.True(master.IsOk);
        Assert.True(master.Value!.Accounts.Single(account => account.Id == AccountsState.MainId).IsMaster);

        var off = await _remote.Subscriptions.SetSharedMemoryAsync(AccountsState.MainId, false);
        var nobody = await _remote.Subscriptions.SetSharedMemoryAsync("nobody", false);
        Assert.False(off.Value!.Accounts.Single(account => account.Id == AccountsState.MainId).SharedMemory);
        Assert.Equal(AccountError.NotFound, nobody.Error);
        Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
    }

    /// <summary>The made-up machine runs the store itself: it has no client's part, and says so through the channel.</summary>
    [Fact]
    public async Task The_memory_part_goes_through_the_channel()
    {
        var state = await _remote.Memory.StateAsync(CancellationToken.None);
        var refused = await Assert.ThrowsAsync<BackendException>(() => _remote.Memory.ConnectAsync(24680,
            "aim_0000000000000000", [new MemoryRoute("/home/agents-tray/projects/site-0a1b2c3d", "site")],
            CancellationToken.None));
        var routes = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Memory.SetRoutesAsync([], CancellationToken.None));

        Assert.Equal(MachineMemory.None, state);
        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
        Assert.DoesNotContain("aim_", refused.Message);
        Assert.Equal(BackendErrorCode.Unsupported, routes.Code);
    }

    /// <summary>The sources are checked before a folder is read, so the refusals show that every argument arrived.</summary>
    [Fact]
    public async Task A_transfer_s_arguments_go_through_the_channel()
    {
        TransferKind[] kinds = [TransferKind.Skills, TransferKind.Servers];

        var unknown = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Subscriptions.TransferAsync(AccountsState.MainId, ["nobody"], kinds));
        var itself = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Subscriptions.TransferPreviewAsync(AccountsState.MainId, AgentKind.Claude, [AccountsState.MainId],
                kinds));
        var forNew = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Subscriptions.TransferPreviewAsync(null, AgentKind.Codex, ["nobody"], kinds));
        var added = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Subscriptions.AddWithFolderAsync(AgentKind.Codex, "Team", [], ["nobody"], false));

        Assert.Equal(BackendErrorCode.InvalidArgument, unknown.Code);
        Assert.Contains("nobody", unknown.Message);
        Assert.Equal(BackendErrorCode.InvalidArgument, itself.Code);
        Assert.Contains("itself", itself.Message);
        Assert.Equal(BackendErrorCode.InvalidArgument, forNew.Code);
        Assert.Equal(BackendErrorCode.InvalidArgument, added.Code);
    }

    [Fact]
    public async Task The_machine_s_own_refusal_comes_back_typed()
    {
        var refused = await Assert.ThrowsAsync<BackendException>(
            () => _remote.Commands.SignInAsync(AgentKind.Codex, "codex"));

        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
        Assert.Equal(NoCommands.Why, refused.Message);
    }

    [Fact]
    public async Task A_call_before_the_hello_is_refused()
    {
        await using var raw = new RpcConnection(Connect());
        raw.Start();

        var refused = await Assert.ThrowsAsync<BackendException>(() =>
            raw.CallAsync<SessionsSnapshot>(MachineProtocol.ScansScan, RpcArgs.Of("query", new SessionsQuery(false, 0, 0))));

        Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
    }

    [Fact]
    public async Task The_machine_has_company_while_a_backend_is_connected_and_remembers_that_one_came()
    {
        Assert.Null(_server.IdleSince);
        Assert.True(_server.HadCompany);

        await _remote.DisposeAsync();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (_server.IdleSince is null && DateTime.UtcNow < deadline) await Task.Delay(20);

        Assert.NotNull(_server.IdleSince);
        Assert.True(_server.HadCompany);
    }

    /// <summary>A machine that answers no command: each is refused.</summary>
    private sealed class NoCommands : IMachineCommands
    {
        public const string Why = "This machine opens no terminals.";

        public Task<LaunchCommand> SignInAsync(AgentKind agent, string accountId) => Refused();

        public Task<LaunchCommand> InstallAsync(AgentKind agent, InstallMethod method) => Refused();

        public Task<LaunchCommand> SwitchAsync(AgentInstall install, string version) => Refused();

        public Task<LaunchCommand> UninstallAsync(AgentInstall install) => Refused();

        private static Task<LaunchCommand> Refused()
        {
            return Task.FromException<LaunchCommand>(new BackendException(BackendErrorCode.Unsupported, Why));
        }
    }

    private Stream Connect()
    {
        return LocalTransports.For(_folder, Socket).Connect() ?? throw new IOException("The machine does not listen.");
    }
}
