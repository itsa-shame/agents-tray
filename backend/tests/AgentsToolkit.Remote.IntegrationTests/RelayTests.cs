using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Backend;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R2's check (docs/remote-agents/PLAN.md): a hand-installed server part answers <c>hello</c> and
///     <c>sessions.scan</c> through <c>relay</c>, by the real path: the tray's SSH configuration, the system's ssh, relay
///     on the server, the backend there in server mode. Its server-mode behaviour on the way (data folder, refusals,
///     lifetime, SIGTERM), and a password login through the CLI as ssh's askpass helper.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class RelayTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private static readonly TimeSpan Ending = TimeSpan.FromSeconds(15);

    /// <summary>What a server part that did not end says: every process with its command line, and its log's end.</summary>
    private const string StillRunning =
        "for p in /proc/[0-9]*; do echo \"${p#/proc/} $(tr '\\0' ' ' < $p/cmdline 2>/dev/null)\"; done; " +
        $"tail -n 30 {SshServer.DataDir}/logs/server-*.log {SshServer.DataDir}/logs/cli-*.log 2>&1; true";

    private static string Cli =>
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "agents-toolkit-cli.exe" : "agents-toolkit-cli");

    [Theory]
    [InlineData("debian:12-slim")]
    [InlineData("ubuntu:22.04")]
    [InlineData("ubuntu:24.04")]
    [InlineData("ubuntu:26.04")]
    public async Task A_hand_installed_server_part_answers_through_relay(string image)
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SshServer.StartAsync(image, package.Folder, key.PublicKey, password);
        var machine = ServerMachine.Server("it", "Test server",
            new SshEndpoint(server.Address, server.Port, SshServer.ServiceUser, key.PrivateKey));
        var remote = Remote(local, machine, Path.Combine(local.Path, "instance"), loggers);
        var connector = new ServerConnector(remote, loggers);

        // The host key is not trusted yet: ssh refuses without asking.
        var unknown = await Assert.ThrowsAsync<BackendException>(() => connector.ConnectAsync(machine));
        Assert.Equal(ServerProblem.HostKeyUnknown, ServerConnectException.Of(unknown));

        // Read before the first login, the key is the one the server has; once trusted, ssh gets through.
        var scan = remote.ScanHostKeys(server.Address, server.Port);
        var key25519 = Assert.IsType<HostKey>(scan.Preferred);
        Assert.Equal("ssh-ed25519", key25519.Type);
        Assert.Equal(await server.FingerprintAsync(key25519.Type), key25519.Fingerprint);
        remote.TrustHostKey(server.Address, server.Port, key25519);

        await using (var link = await connector.ConnectAsync(machine))
        {
            var snapshot = await link.Host.Scans.ScanAsync(new SessionsQuery(false), CancellationToken.None);
            Assert.Null(snapshot.Error);
            Assert.Empty(snapshot.Sessions);
            Assert.Contains(link.Host.State.Current.Accounts, account => account.Id == AccountsState.MainId);

            // Not a copy's name: the server's own refusal comes back typed, and is logged there.
            var refused = await Assert.ThrowsAsync<BackendException>(() => link.Host.Copies.PrepareAsync("../outside",
                new CopySetup(false, LineEndingChoice.None), CancellationToken.None));
            Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
            Assert.Equal("700\n", await server.RunAsync($"stat -c %a {SshServer.DataDir}"));
            Assert.Single(await server.BackendPidsAsync());
        }

        // Without a backend or a runner, the server part ends by itself; the refusal left a line in its log.
        if (!await SshServer.WaitUntilAsync(async () => (await server.BackendPidsAsync()).Count == 0, Ending))
            Assert.Fail($"the server part still runs {Ending.TotalSeconds:0} s after the last connection went\n" +
                        await server.RunAsync(StillRunning));
        Assert.Contains("machine.copies.prepare refused (InvalidArgument)",
            await server.RunAsync($"cat {SshServer.DataDir}/logs/server-*.log"));

        // SIGTERM stops it cleanly: its log says so and its socket is gone.
        await using (var link = await connector.ConnectAsync(machine))
        {
            await link.Host.Scans.ScanAsync(new SessionsQuery(false), CancellationToken.None);
            foreach (var pid in await server.BackendPidsAsync()) await server.RunAsync($"kill -TERM {pid}");

            Assert.True(await SshServer.WaitUntilAsync(async () => (await server.BackendPidsAsync()).Count == 0, Ending),
                $"the server part still runs {Ending.TotalSeconds:0} s after SIGTERM");
            Assert.Contains("server: exiting (stopped)",
                await server.RunAsync($"cat {SshServer.DataDir}/logs/server-*.log"));
            Assert.False(await server.HoldsAsync($"test -e {SshServer.DataDir}/backend/backend.sock"));
        }

        await A_password_login_goes_through_the_askpass_helper(local, server, machine, password, loggers);
    }

    /// <summary>
    ///     The setup login: ssh asks the tray's CLI (its askpass helper), which asks a backend of this process for the
    ///     password by the ticket's reference.
    /// </summary>
    private async Task A_password_login_goes_through_the_askpass_helper(TempDir local, SshServer server,
        ServerMachine machine, string password, ILoggerFactory loggers)
    {
        var instance = Path.Combine(local.Path, "askpass-backend");
        var backend = BackendFactory.Open(new BackendOptions(Host.Current, Cli, true), loggers);
        var listener = LocalTransports.For(instance, BackendProtocol.SocketName).Listen();
        var channel = new BackendServer(backend, listener, loggers.CreateLogger<BackendServer>());
        var serving = channel.RunAsync();
        try
        {
            using var ticket = backend.Remote.Askpass.Issue(password);
            var remote = Remote(local, machine, instance, loggers);

            var spec = remote.PasswordCommand(new SshLogin(server.Address, server.Port, SshServer.PasswordUser),
                RemoteCommand.Reporting("id", "-un"), ticket);
            var result = await SshProcess.RunAsync(spec with
            {
                // The askpass CLI's own files go to the test's scratch home, never to this user's data folder.
                Environment = new Dictionary<string, string?>(spec.Environment, StringComparer.Ordinal)
                {
                    ["USERPROFILE"] = local.Path, ["HOME"] = local.Path, ["XDG_DATA_HOME"] = local.Combine("share")
                }
            }, TimeSpan.FromSeconds(60), "setup login", loggers.CreateLogger<RelayTests>());

            Assert.True(result.ExitCode == 0, $"ssh ended with {result.ExitCode}: {result.Error}");
            Assert.Equal(SshServer.PasswordUser, result.Output.Trim());
            var cliPaths = AppPaths.For(Host.Current, local.Path, local.Combine("AppData", "Local"), local.Combine("share"));
            Assert.Contains("askpass: answered",
                File.ReadAllText(Assert.Single(Directory.GetFiles(cliPaths.LogDir, "cli-*.log"))));
        }
        finally
        {
            await channel.DisposeAsync();
            await serving;
        }
    }

    /// <summary>The SSH layer over the test's scratch folder: the tray's files there, the user's own files there too.</summary>
    private static RemoteService Remote(TempDir local, ServerMachine machine, string instance, ILoggerFactory loggers)
    {
        Directory.CreateDirectory(local.Combine("AppData", "Local"));
        var user = new SshUserFiles(local.Combine("home-ssh", "config"), local.Combine("home-ssh", "known_hosts"));
        Directory.CreateDirectory(local.Combine("home-ssh"));
        File.WriteAllText(user.Config, "");
        return new RemoteService(new AppPaths(local.Combine("data")), Host.Current, user,
            () => new StoredMachines([machine]), new ProcessCommandRunner(TimeSpan.FromSeconds(30)), Cli, instance,
            loggers);
    }
}
