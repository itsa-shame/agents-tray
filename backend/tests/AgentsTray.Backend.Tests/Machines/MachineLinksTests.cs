using System.Diagnostics;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Sessions;
using AgentsTray.Backend.Subscriptions;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.State;
using AgentsTray.MachineHost.Runners;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Machines;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Tests.Machines;

/// <summary>
///     The local backend's links to servers (R4): connected from the first client on, their states, the servers' data in
///     the published state and the scans, calls routed, and this computer's answers never held back by a server.
/// </summary>
public sealed class MachineLinksTests : IAsyncLifetime
{
    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-tray", null), "0.10.0+1111111");

    private static readonly ServerMachine Lab = ServerMachine.Server("lab", "Lab",
        new SshEndpoint("203.0.113.11", 22, "agents-tray", null), "0.10.0+1111111");

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private readonly FakeServers _servers = new();
    private readonly AppState _state;
    private readonly MachineLinks _links;
    private readonly MergedState _published;
    private readonly MachineRouter _router;

    public MachineLinksTests()
    {
        _state = new AppState(new AppPaths("/home/user/.local/share/AgentsTray"), AppConfig.Defaults("/home/user"),
            AccountsState.Initial(DateTimeOffset.UnixEpoch), new UnsavedSettingsStore());
        _links = new MachineLinks(_state, _servers, TimeProvider.System, NullLoggerFactory.Instance);
        _published = new MergedState(_state, true, _links);
        _router = new MachineRouter(() => _state.Config.Machines, _links);
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _links.DisposeAsync();
    }

    [Fact]
    public async Task Nothing_connects_before_the_first_client_then_every_stored_server_does()
    {
        Store(Build);
        await Task.Delay(100);
        Assert.Empty(_servers.Attempts);
        Assert.Empty(_links.All);

        _links.Start();

        await Until(() => _links.Find("build")?.State.IsConnected == true);
        Assert.Equal(["build"], _servers.Attempts);
    }

    [Fact]
    public async Task A_connected_server_s_subscriptions_and_settings_are_published_stamped_after_this_computer_s()
    {
        Store(Build);
        var changes = 0;
        _published.Changed += (_, _) => Interlocked.Increment(ref changes);

        _links.Start();
        await Until(() => _published.Servers.Count == 1);

        var accounts = _published.Accounts;
        Assert.Equal(AccountsState.MainId, accounts.Accounts[0].Id);
        Assert.Null(accounts.Accounts[0].MachineId);
        var serverMain = Assert.Single(accounts.Accounts, a => a is { Id: AccountsState.MainId, MachineId: "build" });
        Assert.Equal("build/main", serverMain.Key);
        Assert.Contains(accounts.Accounts, a => a is { Id: "work", MachineId: "build" });
        Assert.Equal(AccountsState.MainId, accounts.Find(AccountsState.MainId)!.Key);
        Assert.All(accounts.Accounts, a => Assert.Null(a.ProtectedToken));
        Assert.Equal("build", _published.Servers[0].MachineId);
        Assert.True(changes > 0);
    }

    [Fact]
    public async Task A_lost_link_keeps_the_subscriptions_drops_the_sessions_and_connects_again()
    {
        Store(Build);
        _links.Start();
        await Until(() => _links.Find("build")?.State.IsConnected == true);
        var server = _links.Find("build")!;
        await server.RefreshScanAsync(new SessionsQuery(true, 5, 5));
        Assert.NotEmpty(server.Data.Scan!.Sessions);
        var states = new List<MachineConnectionState>();
        server.StateChanged += connection => { lock (states) states.Add(connection.State.State); };

        _servers.Refusing["build"] = ServerProblem.Unreachable;
        _servers.Drop("build");

        await Until(() => server.State.State == MachineConnectionState.Unreachable);
        Assert.Empty(server.Data.Scan!.Sessions);
        Assert.Contains(_published.Accounts.Accounts, a => a.MachineId == "build");
        Assert.Equal(ServerProblem.Unreachable, server.State.Problem);
        Assert.NotNull(server.State.RetryAt);
        var part = server.Data.ScanPart(false, true, DateTimeOffset.UtcNow);
        Assert.True(part!.Server.Stale);
        Assert.Empty(part.Sessions);
        Assert.NotEmpty(part.Usage);

        _servers.Refusing.Remove("build");
        await Until(() => server.State.IsConnected);
        lock (states) Assert.Contains(MachineConnectionState.Connecting, states);
    }

    [Fact]
    public async Task A_server_part_of_another_build_needs_an_update_and_an_update_wakes_it()
    {
        _servers.Refusing["build"] = ServerProblem.OtherBuild;
        Store(Build);
        _links.Start();

        await Until(() => _links.Find("build")?.State.State == MachineConnectionState.NeedsUpdate);
        var state = _links.Find("build")!.State;
        Assert.Equal(ServerProblem.OtherBuild, state.Problem);
        Assert.Equal("0.0.1+old", state.Build);
        Assert.True(state.RetryAt > DateTimeOffset.UtcNow.AddMinutes(4));

        _servers.Refusing.Remove("build");
        Store(Build with { KnownBuild = "0.10.0+2222222" });

        await Until(() => _links.Find("build")?.State.IsConnected == true);
    }

    [Fact]
    public async Task A_forgotten_server_goes_with_its_data_and_its_link()
    {
        Store(Build);
        _links.Start();
        await Until(() => _published.Servers.Count == 1);

        new MachineStore(_state, NullLogger<MachineStore>.Instance).Remove("build");

        await Until(() => _links.All.Count == 0);
        Assert.Empty(_published.Servers);
        Assert.DoesNotContain(_published.Accounts.Accounts, a => a.MachineId == "build");
    }

    [Fact]
    public async Task Two_servers_with_a_main_subscription_each_keep_apart_from_this_computer_s()
    {
        Store(Build);
        Store(Lab);
        _links.Start();
        await Until(() => _published.Servers.Count == 2);

        var mains = _published.Accounts.Accounts.Where(a => a is { Id: AccountsState.MainId }).ToList();
        Assert.Equal([AccountsState.MainId, "build/main", "lab/main"], mains.Select(a => a.Key));
        var labMain = _published.Accounts.Find("lab", AccountsState.MainId)!;
        _state.UpdateAccounts(_state.Accounts.SetDefaultTo(labMain).Value!);
        Assert.Equal("lab", _published.Accounts.DefaultFor(AgentKind.Claude).MachineId);
        Assert.Null(_state.Accounts.DefaultFor(AgentKind.Claude).MachineId);
    }

    [Fact]
    public async Task A_scan_holds_the_server_s_sessions_and_usage_by_key_once_the_server_answered()
    {
        Store(Build);
        _links.Start();
        await Until(() => _links.Find("build")?.State.IsConnected == true);
        var api = Sessions(new DemoData(Host.Current, DateTimeOffset.UtcNow));
        var query = new SessionsQuery(true, 5, 5);

        SessionsSnapshot snapshot;
        var watch = Stopwatch.StartNew();
        do snapshot = await api.ScanAsync(query);
        while (snapshot.Servers.Count == 0 && watch.Elapsed < Wait);

        var server = Assert.Single(snapshot.Servers);
        Assert.Equal("build", server.MachineId);
        Assert.Contains(snapshot.Sessions, s => s.MachineId is null);
        Assert.Contains(snapshot.Sessions, s => s.MachineId == "build");
        Assert.Contains(snapshot.Usage.Keys, key => key.StartsWith("build/", StringComparison.Ordinal));
        Assert.All(snapshot.Usage.Where(e => e.Key.StartsWith("build/", StringComparison.Ordinal)),
            e => Assert.Equal("build", e.Value.MachineId));
        Assert.True(snapshot.Recent.Count <= query.RecentSessions);
        Assert.NotEmpty(snapshot.InstalledOn("build"));
    }

    [Fact]
    public async Task A_link_s_first_scan_answer_is_published_and_the_same_answer_again_is_not()
    {
        Store(Build);
        _links.Start();
        await Until(() => _links.Find("build")?.State.IsConnected == true);
        var server = _links.Find("build")!;
        var changes = 0;
        _published.Changed += (_, _) => Interlocked.Increment(ref changes);
        var query = new SessionsQuery(false, 0, 0);

        await server.RefreshScanAsync(query);
        Assert.Equal(1, Volatile.Read(ref changes));
        Assert.NotEmpty(server.Data.Scan!.Installed);

        await server.RefreshScanAsync(query);
        Assert.Equal(1, Volatile.Read(ref changes));

        // A new link: its first answer is news again (the clients' scans had the server's part without sessions).
        var first = server.Link;
        _servers.Drop("build");
        await Until(() => server.Link is { } link && !ReferenceEquals(link, first) && server.State.IsConnected);
        var connected = Volatile.Read(ref changes);
        await server.RefreshScanAsync(query);
        Assert.Equal(connected + 1, Volatile.Read(ref changes));
    }

    [Fact]
    public void A_scan_answer_is_news_on_a_new_link_or_with_other_agents_plan_or_error_not_for_sessions_alone()
    {
        var first = new DemoData(Host.Current, DateTimeOffset.UtcNow).Scan(new SessionsQuery(false, 0, 0)) with
        {
            Installed = [AgentKind.Claude], SignedIn = [AgentKind.Claude], MainPlan = "max", Error = null
        };
        var later = first with
        {
            Sessions = first.Sessions.Skip(1).ToList(), Usage = new Dictionary<string, AccountUsage>(),
            Now = first.Now.AddSeconds(2)
        };

        Assert.True(ServerData.IsNews(null, first));
        Assert.False(ServerData.IsNews(first, later));
        Assert.True(ServerData.IsNews(first, first with { Installed = [AgentKind.Claude, AgentKind.Codex] }));
        Assert.True(ServerData.IsNews(first, first with { SignedIn = [] }));
        Assert.True(ServerData.IsNews(first, first with { MainPlan = "pro" }));
        Assert.True(ServerData.IsNews(first, first with { Error = "the transcripts could not be read" }));
    }

    [Fact]
    public async Task A_server_that_never_answers_holds_back_no_scan_of_this_computer()
    {
        _servers.Hanging.Add("build");
        Store(Build);
        _links.Start();
        await Until(() => _links.Find("build")?.State.IsConnected == true);
        var api = Sessions(new DemoData(Host.Current, DateTimeOffset.UtcNow));

        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 5; i++)
        {
            var snapshot = await api.ScanAsync(new SessionsQuery(true, 5, 5));
            Assert.Empty(snapshot.Servers);
            Assert.NotEmpty(snapshot.Sessions);
        }

        var history = await api.HistoryAsync([], 10);
        Assert.All(history, session => Assert.Null(session.MachineId));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"took {watch.Elapsed}");
    }

    [Fact]
    public async Task A_call_naming_a_server_goes_to_its_backend_and_comes_back_stamped()
    {
        Store(Build);
        _links.Start();
        await Until(() => _links.Find("build")?.State.IsConnected == true);
        var subscriptions = new SubscriptionsApi(Hosts(), null!, _router, () => _published.Accounts);

        var renamed = await subscriptions.RenameAsync("build", "work", "Office");

        Assert.True(renamed.IsOk);
        Assert.All(renamed.Value!.Accounts, a => Assert.Equal("build", a.MachineId));
        Assert.Equal("Office", renamed.Value.Find("build", "work")!.Name);
        var refused = await Assert.ThrowsAsync<BackendException>(() => subscriptions.RenameAsync("lab", "work", "x"));
        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
    }

    [Fact]
    public async Task A_server_s_default_is_the_local_user_s_choice_saved_here_by_its_key()
    {
        Store(Build);
        _links.Start();
        await Until(() => _published.Servers.Count == 1);
        var service = new Core.Services.Subscriptions.SubscriptionsService(null!, _state, null!, null!,
            NullLogger<Core.Services.Subscriptions.SubscriptionsService>.Instance);
        var subscriptions = new SubscriptionsApi(Hosts(), service, _router, () => _published.Accounts);

        var set = await subscriptions.SetDefaultAsync("build", "work");
        var missing = await subscriptions.SetDefaultAsync("build", "nobody");

        Assert.True(set.IsOk);
        Assert.Equal("build/work", _state.Accounts.DefaultAccountId);
        Assert.Equal(AccountError.NotFound, missing.Error);
    }

    private SessionsApi Sessions(DemoData local)
    {
        return new SessionsApi(local, new AgentsTray.MachineHost.Runners.RunnerRegistry(_ => null), null!,
            new MachineHosts(TestMachines.Scanning(local), _router), _router, _links, TimeProvider.System);
    }

    /// <summary>The machines of a call: the servers through the links; this computer's host is not asked here.</summary>
    private MachineHosts Hosts()
    {
        return new MachineHosts(null!, _router);
    }

    private void Store(ServerMachine server)
    {
        var config = _state.Config;
        _state.UpdateConfig(config with { Machines = config.Machines.With(server) });
    }

    private static async Task Until(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > Wait) Assert.Fail("the condition did not come true in time");

            await Task.Delay(20);
        }
    }
}
