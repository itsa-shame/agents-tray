using System.IO.Pipes;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Sandbox.Emulators.Tools;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerBackend;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;
using AgentsToolkit.Sandbox.Tests.Services.Ssh;

namespace AgentsToolkit.Sandbox.Tests.Services.ServerBackend;

/// <summary>
///     A fake server's relay answered by the played backend, reached through the tray's own relay command line and SSH
///     configuration, spoken to with the protocol's own connection.
/// </summary>
public class PlayedServerBackendTests
{
    private const string Build = "0.10.0+abcdef0";

    [Fact]
    public async Task The_relay_answers_hello_with_the_uploaded_build_a_scan_and_a_copys_folder()
    {
        var scenario = new JsonObject
        {
            ["backend"] = "played", ["usage"] = new JsonObject { ["main"] = new JsonObject { ["fiveHour"] = 42, ["weekly"] = 17 } }
        };
        using var fixture = new FakeServerFixture(scenario);
        var config = ServiceUserLogin(fixture);
        fixture.Server.Update(FakeServerFixture.Owner, state => state with { ServiceUser = true, Build = Build });
        var spec = SshCommandLine.Batch("ssh", new SshTarget(config, SshConfigText.HostOf("s1")),
            RemoteCommand.Exec(ServerNames.Current.Cli, ServerLayout.RelayCommand));

        using var toServer = new AnonymousPipeServerStream(PipeDirection.Out);
        using var serverInput = new AnonymousPipeClientStream(PipeDirection.In, toServer.ClientSafePipeHandle);
        using var fromServer = new AnonymousPipeServerStream(PipeDirection.In);
        using var serverOutput = new AnonymousPipeClientStream(PipeDirection.Out, fromServer.ClientSafePipeHandle);
        var relay = Task.Run(() => new AgentsToolkit.Sandbox.Services.Ssh.SshClient(serverInput, serverOutput, new MemoryStream(),
            fixture.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance).RunAsync(spec.Arguments));
        await using (var client = new RpcConnection(new DuplexStream(fromServer, toServer)))
        {
            client.Start();
            var welcome = await client.CallAsync<MachineWelcome>(MachineProtocol.Hello, new MachineHello(MachineProtocol.Version, Build));
            var scan = await client.CallAsync<SessionsSnapshot>(MachineProtocol.ScansScan,
                RpcArgs.Of("query", new SessionsQuery(false)));
            var folder = await client.CallAsync<string>(MachineProtocol.CopiesPrepare,
                RpcArgs.Of("name", "site-0a1b2c3d", "setup", new CopySetup(false, LineEndingChoice.Lf)));
            var refused = await Assert.ThrowsAsync<BackendException>(() =>
                client.CallAsync<object>(MachineProtocol.InstallationsSnapshot, RpcArgs.Empty));

            Assert.Equal(Build, welcome.Build);
            Assert.Equal(MachineProtocol.Version, welcome.Protocol);
            Assert.Equal(42, scan.Usage["main"].FiveHour?.Percent);
            Assert.EndsWith("/projects/site-0a1b2c3d", folder, StringComparison.Ordinal);
            Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
            toServer.Close();
        }

        Assert.Equal(0, await relay.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Theory]
    [InlineData(null, "0.9.0+0000000")]
    [InlineData("0.8.0+1111111", "0.8.0+1111111")]
    public async Task An_older_server_part_says_hello_with_its_build_unless_the_scenario_names_one(string? scenarioBuild,
        string expected)
    {
        var scenario = new JsonObject { ["backend"] = "played", ["build"] = scenarioBuild };
        using var fixture = new FakeServerFixture(scenario);
        var config = ServiceUserLogin(fixture);
        // An older tray's part there: its build in the state, as a test leaves it (FakeServer.installedBuild).
        fixture.Server.Update(FakeServerFixture.Owner, state => state with { ServiceUser = true, Build = "0.9.0+0000000" });
        var spec = SshCommandLine.Batch("ssh", new SshTarget(config, SshConfigText.HostOf("s1")),
            RemoteCommand.Exec(ServerNames.Current.Cli, ServerLayout.RelayCommand));

        using var toServer = new AnonymousPipeServerStream(PipeDirection.Out);
        using var serverInput = new AnonymousPipeClientStream(PipeDirection.In, toServer.ClientSafePipeHandle);
        using var fromServer = new AnonymousPipeServerStream(PipeDirection.In);
        using var serverOutput = new AnonymousPipeClientStream(PipeDirection.Out, fromServer.ClientSafePipeHandle);
        var relay = Task.Run(() => new AgentsToolkit.Sandbox.Services.Ssh.SshClient(serverInput, serverOutput, new MemoryStream(),
            fixture.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance).RunAsync(spec.Arguments));
        await using (var client = new RpcConnection(new DuplexStream(fromServer, toServer)))
        {
            client.Start();
            var welcome = await client.CallAsync<MachineWelcome>(MachineProtocol.Hello, new MachineHello(MachineProtocol.Version, Build));

            Assert.Equal(expected, welcome.Build);
            toServer.Close();
        }

        Assert.Equal(0, await relay.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void A_played_history_lists_the_scenarios_sessions_newest_first_without_the_excluded_ones()
    {
        const string copy = "/home/agents-toolkit/projects/site-0a1b2c3d";
        var scenario = ScenarioJson.Scenario(new JsonObject
        {
            ["history"] = new JsonArray(Recent("s-old", copy, "2026-12-01T10:00:00Z"),
                Recent("s-new", copy, "2026-12-02T10:00:00Z"), Recent("s-running", copy, "2026-12-03T10:00:00Z"))
        });
        using var fixture = new FakeServerFixture();

        var history = new PlayedSessions(fixture.Server, scenario, new ServerState()).History(["s-running"], 10);

        Assert.Equal(["s-new", "s-old"], history.Select(session => session.SessionId));
        Assert.Equal(copy, history[0].Cwd);
        Assert.Equal("Fix the build", history[0].Title);
        Assert.Equal("", history[0].PromptText);
        Assert.Equal(AgentKind.Claude, history[0].Agent);
        Assert.Empty(new PlayedSessions(fixture.Server, ScenarioJson.Scenario(new JsonObject()), new ServerState()).History([], 10));
        // A detailed scan carries them as its recent sessions; a brief one none.
        var played = new PlayedSessions(fixture.Server, scenario, new ServerState());
        Assert.Equal(["s-running", "s-new"], played.Scan(new SessionsQuery(true, 2)).Recent.Select(session => session.SessionId));
        Assert.Empty(played.Scan(SessionsQuery.Brief).Recent);
    }

    private static JsonObject Recent(string id, string cwd, string at)
    {
        return new JsonObject
        {
            ["sessionId"] = id, ["title"] = "Fix the build", ["cwd"] = cwd, ["lastActivity"] = at, ["agent"] = "claude"
        };
    }

    [Fact]
    public void A_scenarios_build_replaces_the_one_in_the_real_backends_welcome_only()
    {
        const string welcome = "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocol\":1,\"build\":\"0.10.0+abcdef0\",\"state\":{}}}";
        const string scan = "{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{\"sessions\":[]}}";

        var rewritten = RealServerBackend.Rewritten(welcome, "0.9.0+0000000", out var isWelcome);
        var other = RealServerBackend.Rewritten(scan, "0.9.0+0000000", out var isOther);

        Assert.True(isWelcome);
        Assert.Equal("0.9.0+0000000", JsonNode.Parse(rewritten)!["result"]!["build"]!.GetValue<string>());
        Assert.False(isOther);
        Assert.Equal(scan, other);
    }

    /// <summary>The tray's SSH configuration naming the server (s1) with a key the service user accepts.</summary>
    private static string ServiceUserLogin(FakeServerFixture fixture)
    {
        var key = Path.Combine(fixture.Home, ".ssh", "id_tray");
        Directory.CreateDirectory(Path.GetDirectoryName(key)!);
        File.WriteAllText(key, "made-up");
        var line = SshKeygenEmulator.PublicLine(new byte[32], "tray");
        File.WriteAllText(key + ".pub", line + "\n");
        Directory.CreateDirectory(Path.Combine(fixture.Server.Home, ".ssh"));
        File.WriteAllText(Path.Combine(fixture.Server.Home, ".ssh", "authorized_keys"), line + "\n");
        var knownHosts = SshClientTests.Trusted(fixture);
        var server = ServerMachine.Server("s1", "Server", SshEndpoint.Checked("203.0.113.10", 22, ServerNames.Current.User, key)!);
        var config = Path.Combine(fixture.Home, "config");
        File.WriteAllText(config, SshConfigText.Of([server], knownHosts,
            new SshUserFiles(Path.Combine(fixture.Home, "user-config"), Path.Combine(fixture.Home, "user-known")), Host.Current));
        return config;
    }
}
