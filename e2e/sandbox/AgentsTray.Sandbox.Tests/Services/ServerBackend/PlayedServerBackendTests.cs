using System.IO.Pipes;
using System.Text.Json.Nodes;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Remote.Config;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Domain.Config.Machines;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Sandbox.Emulators.Tools;
using AgentsTray.Sandbox.Helpers;
using AgentsTray.Sandbox.Services.ServerBackend;
using AgentsTray.Sandbox.Tests.Services.Ssh;

namespace AgentsTray.Sandbox.Tests.Services.ServerBackend;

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
            RemoteCommand.Exec(ServerLayout.Cli, ServerLayout.RelayCommand));

        using var toServer = new AnonymousPipeServerStream(PipeDirection.Out);
        using var serverInput = new AnonymousPipeClientStream(PipeDirection.In, toServer.ClientSafePipeHandle);
        using var fromServer = new AnonymousPipeServerStream(PipeDirection.In);
        using var serverOutput = new AnonymousPipeClientStream(PipeDirection.Out, fromServer.ClientSafePipeHandle);
        var relay = Task.Run(() => new AgentsTray.Sandbox.Services.Ssh.SshClient(serverInput, serverOutput, new MemoryStream(),
            fixture.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance).RunAsync(spec.Arguments));
        await using (var client = new RpcConnection(new DuplexStream(fromServer, toServer)))
        {
            client.Start();
            var welcome = await client.CallAsync<BackendWelcome>(BackendProtocol.Hello, new BackendHello(BackendProtocol.Version, "test", Build));
            var scan = await client.CallAsync<SessionsSnapshot>(BackendProtocol.SessionsScan,
                RpcArgs.Of("query", new SessionsQuery(false)));
            var folder = await client.CallAsync<string>(BackendProtocol.LaunchPrepareFolder, RpcArgs.Of("name", "site-0a1b2c3d"));
            var refused = await Assert.ThrowsAsync<BackendException>(() =>
                client.CallAsync<object>(BackendProtocol.InstallationsSnapshot, RpcArgs.Of("machineId", (string?)null)));

            Assert.Equal(Build, welcome.Build);
            Assert.Equal(BackendProtocol.Version, welcome.Protocol);
            Assert.Equal(42, scan.Usage["main"].FiveHour?.Percent);
            Assert.EndsWith("/projects/site-0a1b2c3d", folder, StringComparison.Ordinal);
            Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
            toServer.Close();
        }

        Assert.Equal(0, await relay.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void A_scenarios_build_replaces_the_one_in_the_real_backends_welcome_only()
    {
        const string welcome = "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocol\":4,\"info\":{},\"state\":{},\"build\":\"0.10.0+abcdef0\"}}";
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
        var server = ServerMachine.Server("s1", "Server", SshEndpoint.Checked("203.0.113.10", 22, ServerLayout.ServiceUser, key)!);
        var config = Path.Combine(fixture.Home, "config");
        File.WriteAllText(config, SshConfigText.Of([server], knownHosts,
            new SshUserFiles(Path.Combine(fixture.Home, "user-config"), Path.Combine(fixture.Home, "user-known")), Host.Current));
        return config;
    }
}
