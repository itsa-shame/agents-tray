using System.Collections.Concurrent;
using System.Text.Json;
using AgentsToolkit.Backend.Ide;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Ide;

/// <summary>The hub with helpers on a real local channel: each test's helper answers ide.open, ide.focus and ide.close.</summary>
public sealed class IdeHelperHubTests : IAsyncLifetime
{
    private const string Launch = "0123456789abcdef0123456789abcdef";
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-ide-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly List<RpcConnection> _connections = [];
    private ILocalListener _listener = null!;
    private ILocalTransport _transport = null!;

    private static string Project => OperatingSystem.IsWindows() ? @"C:\Users\user\Projects\site" : "/home/user/Projects/site";

    public Task InitializeAsync()
    {
        Directory.CreateDirectory(_folder);
        _transport = LocalTransports.For(_folder, "hub.sock");
        _listener = _transport.Listen();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        foreach (var connection in _connections) await connection.DisposeAsync();
        _listener.Dispose();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task A_launch_waits_for_a_helper_of_its_ide_with_its_folder_then_focus_and_close_go_to_it()
    {
        var hub = Hub();
        hub.Launch(Request("vscode"));
        var other = await HelperAsync(hub, "cursor", [Project]);
        var helper = await HelperAsync(hub, "vscode", [Project]);

        var open = await helper.Opened.Task.WaitAsync(Wait);
        Assert.Equal(new IdeOpen(Launch, Project, "Claude", []) with { Command = open.Command }, open);
        Assert.Equal(["agents-toolkit-cli", "run", "--launch", Launch], open.Command);
        await WaitUntilAsync(async () => await hub.FocusAsync(Launch));
        Assert.True(await hub.CloseAsync(Launch));
        Assert.Equal([IdeProtocol.Open, IdeProtocol.Focus, IdeProtocol.Close], helper.Asked.Distinct());
        Assert.Empty(other.Asked);
    }

    [Fact]
    public async Task A_folder_the_helper_reports_later_takes_the_waiting_launch()
    {
        var hub = Hub();
        var (helper, server) = await HelperWithServerAsync(hub, "rider", []);
        hub.Launch(Request("rider"));
        await Task.Delay(200);
        Assert.Empty(helper.Asked);

        hub.Folders(server, new IdeFolders([Project + Path.DirectorySeparatorChar]));

        Assert.Equal(Launch, (await helper.Opened.Task.WaitAsync(Wait)).Launch);
    }

    [Fact]
    public async Task An_ide_awaits_its_restart_until_a_helper_of_it_attaches()
    {
        var hub = Hub();
        Assert.False(hub.AwaitsRestart("rider"));

        hub.AwaitRestart("rider");
        await HelperAsync(hub, "webstorm", [Project]);
        Assert.True(hub.AwaitsRestart("rider"));

        await HelperAsync(hub, "rider", [Project]);
        Assert.False(hub.AwaitsRestart("rider"));
    }

    [Fact]
    public async Task A_refused_launch_is_dropped_and_told()
    {
        var hub = Hub();
        var dropped = new TaskCompletionSource<IdeRequest>();
        hub.Dropped += launch => dropped.TrySetResult(launch);
        await HelperAsync(hub, "vscode", [Project], new IdeOpenResult(false, IdeProtocol.Refused, "not the tray's CLI"));

        hub.Launch(Request("vscode"));

        Assert.Equal(Launch, (await dropped.Task.WaitAsync(Wait)).Id);
        Assert.False(await hub.FocusAsync(Launch));
    }

    [Fact]
    public async Task A_launch_no_helper_opens_is_dropped_after_its_time()
    {
        var hub = Hub(TimeSpan.FromMilliseconds(300));
        var dropped = new TaskCompletionSource<IdeRequest>();
        hub.Dropped += launch => dropped.TrySetResult(launch);
        await HelperAsync(hub, "vscode", [Project], new IdeOpenResult(false, IdeProtocol.FolderNotOpen, "closed meanwhile"));

        hub.Launch(Request("vscode"));

        Assert.Equal(Launch, (await dropped.Task.WaitAsync(Wait)).Id);
    }

    [Fact]
    public async Task A_cancelled_launch_waits_no_more()
    {
        var hub = Hub(TimeSpan.FromMilliseconds(200));
        var dropped = false;
        hub.Dropped += _ => dropped = true;
        hub.Launch(Request("vscode"));

        hub.Cancel(Launch);
        await Task.Delay(500);
        var helper = await HelperAsync(hub, "vscode", [Project]);
        await Task.Delay(200);

        Assert.False(dropped);
        Assert.Empty(helper.Asked);
    }

    [Fact]
    public async Task A_helper_that_attaches_again_with_its_launches_gets_their_focus_and_a_gone_one_nothing()
    {
        var hub = Hub();
        var (_, server) = await HelperWithServerAsync(hub, "webstorm", [Project], launches: [Launch]);

        await WaitUntilAsync(async () => await hub.FocusAsync(Launch));
        hub.TabClosed(server, Launch);

        Assert.False(await hub.FocusAsync(Launch));
        Assert.True(hub.Detach(server));
        Assert.False(hub.Detach(server));
    }

    [Fact]
    public async Task Another_contract_is_refused()
    {
        var hub = Hub();
        var (client, server) = await PairAsync(new FakeHelper(new IdeOpenResult(true)));

        var error = Assert.Throws<BackendException>(() => hub.Attach(server,
            new IdeAttach(99, "vscode", 1, "2.0.0", "1.149.1", [], [])));

        Assert.Equal(BackendErrorCode.InvalidArgument, error.Code);
        Assert.Empty(client.Asked);
    }

    [Fact]
    public async Task Windows_folders_match_case_aside_with_either_slash()
    {
        var hub = new IdeHelperHub(HostOs.Windows, TimeSpan.FromMinutes(1), NullLogger<IdeHelperHub>.Instance);
        hub.Launch(Request("vscode") with { Folder = @"C:\Users\user\Projects\Site" });

        var helper = await HelperAsync(hub, "vscode", ["c:/users/user/projects/site/"]);

        Assert.Equal(Launch, (await helper.Opened.Task.WaitAsync(Wait)).Launch);
    }

    private static IdeHelperHub Hub(TimeSpan? pickUp = null)
    {
        return new IdeHelperHub(Host.Current, pickUp ?? TimeSpan.FromMinutes(1), NullLogger<IdeHelperHub>.Instance);
    }

    private static IdeRequest Request(string app)
    {
        return new IdeRequest(Launch, app, Project, "Claude", ["agents-toolkit-cli", "run", "--launch", Launch],
            DateTimeOffset.UtcNow);
    }

    private async Task<FakeHelper> HelperAsync(IdeHelperHub hub, string app, IReadOnlyList<string> folders,
        IdeOpenResult? open = null)
    {
        return (await HelperWithServerAsync(hub, app, folders, open)).Helper;
    }

    /// <summary>A helper on its own connection, attached to the hub through the backend's end of it.</summary>
    private async Task<(FakeHelper Helper, RpcConnection Server)> HelperWithServerAsync(IdeHelperHub hub, string app,
        IReadOnlyList<string> folders, IdeOpenResult? open = null, IReadOnlyList<string>? launches = null)
    {
        var helper = new FakeHelper(open ?? new IdeOpenResult(true));
        var (_, server) = await PairAsync(helper);
        hub.Attach(server, new IdeAttach(IdeProtocol.Version, app, 4242, "2.0.0", "1.149.1", folders, launches ?? []));
        return (helper, server);
    }

    private async Task<(FakeHelper Client, RpcConnection Server)> PairAsync(FakeHelper helper)
    {
        var accept = _listener.AcceptAsync(CancellationToken.None);
        var stream = _transport.Connect() ?? throw new InvalidOperationException("The channel is not there.");
        var client = new RpcConnection(stream, new RpcHandlers { Request = helper.Answer });
        var server = new RpcConnection(await accept.WaitAsync(Wait));
        _connections.Add(client);
        _connections.Add(server);
        client.Start();
        server.Start();
        return (helper, server);
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var until = DateTime.UtcNow + Wait;
        while (!await condition())
        {
            if (DateTime.UtcNow > until) Assert.Fail("The condition did not become true.");
            await Task.Delay(50);
        }
    }

    /// <summary>A helper's answers: <c>open</c> to ide.open, true to ide.focus and ide.close; every request kept.</summary>
    private sealed class FakeHelper(IdeOpenResult open)
    {
        public ConcurrentQueue<string> Asked { get; } = new();

        public TaskCompletionSource<IdeOpen> Opened { get; } = new();

        public Task<JsonElement?> Answer(string method, RpcParams parameters, CancellationToken cancel)
        {
            Asked.Enqueue(method);
            return Task.FromResult<JsonElement?>(method switch
            {
                IdeProtocol.Open => Opening(parameters.As<IdeOpen>()),
                IdeProtocol.Focus => JsonSerializer.SerializeToElement(new IdeFocusResult(true),
                    ProtocolJson.Info<IdeFocusResult>()),
                IdeProtocol.Close => JsonSerializer.SerializeToElement(new IdeCloseResult(true),
                    ProtocolJson.Info<IdeCloseResult>()),
                _ => throw RpcException.UnknownMethod(method)
            });
        }

        private JsonElement Opening(IdeOpen request)
        {
            if (open.Opened) Opened.TrySetResult(request);
            return JsonSerializer.SerializeToElement(open, ProtocolJson.Info<IdeOpenResult>());
        }
    }
}
