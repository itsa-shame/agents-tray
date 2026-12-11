using System.Reflection;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.Rpc;
using AgentsTray.Client;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Backend.Tests.Rpc;

/// <summary>The client and the server over a real channel, the made-up backend behind it.</summary>
public sealed class BackendProtocolTests : IAsyncLifetime
{
    /// <summary>A machine the made-up backend does not know: every call naming it is refused.</summary>
    private const string Server = "build-server";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-rpc-" + Guid.NewGuid().ToString("N")[..8]);
    private RemoteBackend _client = null!;
    private BackendServer _server = null!;
    private Task _serving = Task.CompletedTask;

    public async Task InitializeAsync()
    {
        var backend = BackendFactory.Open(new BackendOptions(Host.Current, "agents-tray-cli", true),
            NullLoggerFactory.Instance);
        var listener = LocalTransports.For(_folder, BackendProtocol.SocketName).Listen();
        _server = new BackendServer(backend, listener, NullLogger<BackendServer>.Instance);
        _serving = _server.RunAsync();
        _client = await RemoteBackend.ConnectAsync(new BackendClientOptions(_folder, "tests"), NullLogger.Instance);
    }

    public async Task DisposeAsync()
    {
        await _client.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void The_welcome_mirrors_the_state_without_tokens()
    {
        Assert.Equal(Language.En, _client.State.Config.Language);
        Assert.Contains(_client.State.Accounts.Accounts, account => account.Id == "work");
        Assert.All(_client.State.Accounts.Accounts, account => Assert.Null(account.ProtectedToken));
        Assert.False(_client.State.Info.SavesChanges);
    }

    [Fact]
    public async Task A_scan_comes_back_whole()
    {
        var snapshot = await _client.Sessions.ScanAsync(new SessionsQuery(true));

        Assert.Equal(4, snapshot.Sessions.Count);
        Assert.Equal(AgentKinds.All, snapshot.Installed);
        Assert.Equal(3, snapshot.Recent.Count);
        Assert.Equal(4, snapshot.Usage["antigravity"].Windows.Count);
        Assert.Equal(2, (await _client.Sessions.HistoryAsync([], 2)).Count);
    }

    [Fact]
    public async Task A_change_is_in_the_mirror_when_its_call_returns()
    {
        var changes = 0;
        _client.State.Changed += (_, _) => changes++;

        await _client.Settings.SetLanguageAsync(Language.Ru);

        Assert.Equal(Language.Ru, _client.State.Config.Language);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task A_refused_change_is_the_change_s_error_and_a_made_one_is_published()
    {
        var refused = await _client.Subscriptions.RenameAsync(null, "nobody", "Name");
        var renamed = await _client.Subscriptions.RenameAsync(MachineIds.Local, "work", "Office");

        Assert.Equal(AccountError.NotFound, refused.Error);
        Assert.True(renamed.IsOk);
        Assert.Equal("Office", _client.State.Accounts.Find("work")!.Name);
    }

    [Fact]
    public async Task Plans_and_lists_keep_their_kind()
    {
        var installs = await _client.Installations.SnapshotAsync(null);
        var native = installs.For(AgentKind.Claude).Default!;

        Assert.IsType<SwitchPlan.Run>(await _client.Installations.PlanSwitchAsync(native, "2.1.330"));
        Assert.NotNull(await _client.Installations.CachedFeedAsync(null, AgentKind.Codex));
        Assert.NotEmpty(await _client.Installations.InstallMethodsAsync(null, AgentKind.Claude));
    }

    [Fact]
    public async Task The_machines_are_this_computer_alone_until_a_server_is_stored()
    {
        var machines = await _client.Machines.ListAsync();

        var local = Assert.Single(machines);
        Assert.True(local.IsLocal);
        Assert.Equal(DemoData.MachineName, local.Name);
        Assert.Null(local.Endpoint);
    }

    [Fact]
    public async Task A_call_without_a_machine_id_is_about_this_computer()
    {
        var (connection, _) = await new BackendConnector(new BackendClientOptions(_folder, "tests"), NullLogger.Instance)
            .ConnectAsync(new RpcHandlers());
        await using (connection)
        {
            var renamed = await connection.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRename,
                RpcArgs.Of("id", "work", "name", "Office"));

            Assert.True(renamed.IsOk);
            Assert.Equal("Office", renamed.Value!.Find("work")!.Name);
        }
    }

    [Fact]
    public async Task A_call_naming_another_machine_is_refused_and_changes_nothing()
    {
        var changes = 0;
        _client.State.Changed += (_, _) => changes++;
        var install = (await _client.Installations.SnapshotAsync(null)).For(AgentKind.Claude).Default!;
        var session = (await _client.Sessions.ScanAsync(new SessionsQuery(false))).Sessions[0];

        var refusals = new[]
        {
            await Refused(() => _client.Subscriptions.RenameAsync(Server, "work", "Office")),
            await Refused(() => _client.Subscriptions.RemoveAsync(Server, "work")),
            await Refused(() => _client.Settings.SetTileLookAsync(Server, "work", new TileLook(true))),
            await Refused(() => _client.Settings.SetSubscriptionConfigAsync(Server, AgentKind.Claude, "work", null)),
            await Refused(() => _client.Sessions.FocusAsync(Server, session.Pid)),
            await Refused(() => _client.Sessions.StopAsync(SessionStop.Of(session with { MachineId = Server }))),
            await Refused(() => _client.Launch.LaunchAsync(
                new LaunchRequest("/home/user", "work", null) { MachineId = Server })),
            await Refused(() => _client.Launch.SetupTokenAsync(Server)),
            await Refused(() => _client.Installations.SnapshotAsync(Server)),
            await Refused(() => _client.Installations.PlanSwitchAsync(install with { MachineId = Server }, "2.1.330")),
            await Refused(() => _client.Settings.ApplyAsync(new SettingsDraft(Launch: LaunchConfigs.None.With(
                AgentKind.Claude, AgentLaunchConfigs.None with { MachineId = Server }))))
        };

        Assert.All(refusals, refusal => Assert.Equal(BackendErrorCode.MachineUnavailable, refusal.Code));
        Assert.Contains(Server, refusals[0].Message, StringComparison.Ordinal);
        Assert.Equal("Work", _client.State.Accounts.Find("work")!.Name);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task The_cli_s_question_gets_unavailable_from_a_backend_that_saves_nothing()
    {
        var options = new BackendClientOptions(_folder, "cli");
        var (connection, _) = await new BackendConnector(options, NullLogger.Instance).ConnectAsync(new RpcHandlers());
        await using (connection)
        {
            var answer = await connection.CallAsync<System.Text.Json.JsonElement>(BackendProtocol.LaunchSettings,
                RpcArgs.Of("agent", AgentKind.Claude, "account", "main", "config", (string?)null));

            Assert.Equal("unavailable", answer.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task An_unknown_method_and_bad_parameters_are_errors_not_hangs()
    {
        var (connection, _) = await new BackendConnector(new BackendClientOptions(_folder, "tests"), NullLogger.Instance)
            .ConnectAsync(new RpcHandlers());
        await using (connection)
        {
            var unknown = await Assert.ThrowsAsync<BackendException>(() => connection.CallAsync("sessions.nope", null));
            var missing = await Assert.ThrowsAsync<BackendException>(() =>
                connection.CallAsync(BackendProtocol.SessionsScan, RpcArgs.Empty));

            Assert.Equal(BackendErrorCode.Failed, unknown.Code);
            Assert.Contains("sessions.nope", unknown.Message, StringComparison.Ordinal);
            Assert.Contains("query", missing.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_client_counts_until_it_goes_and_an_exit_is_heard()
    {
        Assert.Null(_server.IdleSince);

        await _client.ShutdownAsync(TimeSpan.FromSeconds(5));

        Assert.True(_server.ExitRequested.IsCompleted);
        await WaitFor(() => _server.IdleSince is not null);
    }

    [Fact]
    public async Task A_screenshot_run_sets_no_server_up()
    {
        var refused = await Refused(() => _client.Machines.ProbeAsync(
            new Domain.Machines.SetupLogin("203.0.113.10", 22, "admin", Domain.Machines.SetupAuth.Password) { Password = "pw" }));
        var keys = await Refused(() => _client.Machines.PublicKeysAsync());
        var renamed = await Refused(() => _client.Machines.RenameAsync("build", "build box"));

        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
        Assert.Equal(BackendErrorCode.Unsupported, keys.Code);
        Assert.Equal(BackendErrorCode.Unsupported, renamed.Code);
    }

    [Fact]
    public void Every_method_of_the_protocol_is_served()
    {
        var served = new BackendMethods(BackendFactory.Open(new BackendOptions(Host.Current, "cli", true),
            NullLoggerFactory.Instance)).Names.Concat([BackendProtocol.Hello, BackendProtocol.Exit]);
        var notifications = new[]
        {
            BackendProtocol.StateChanged, BackendProtocol.ScriptFailed, BackendProtocol.HelperSilent,
            BackendProtocol.LaunchSettled, BackendProtocol.MachinesProgress, BackendProtocol.MachinesChanged,
            BackendProtocol.FoldersChanged
        };
        var methods = typeof(BackendProtocol).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(value => value.Contains('.') || value == BackendProtocol.Hello)
            .Except(notifications)
            .Where(value => value != BackendProtocol.SocketName);

        Assert.Equal(methods.Order(StringComparer.Ordinal), served.Order(StringComparer.Ordinal));
    }

    private static async Task<BackendException> Refused(Func<Task> call)
    {
        return await Assert.ThrowsAsync<BackendException>(call);
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
