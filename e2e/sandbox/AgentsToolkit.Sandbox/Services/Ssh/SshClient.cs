using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.ServerSetup;
using AgentsToolkit.Sandbox.Services.ServerSide;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     ssh to a fake server of the sandbox, in OpenSSH's order: the host resolved (an unknown address is a name that does
///     not resolve), the connection (the scenario may leave the server unreachable or refusing), the host key against the
///     known_hosts files (<c>accept-new</c> adds it; strict checking refuses an unknown or changed one), the login
///     (<see cref="SshAuthentication" />), then the command on the server (<see cref="RemoteShell" />), cut when the scenario
///     cuts the connection. ssh's own failures print OpenSSH's words and end with 255; a command's exit code is ssh's.
/// </summary>
public sealed class SshClient(Stream input, Stream output, Stream errors, SshContext context, ILogger logger)
{
    private static readonly TimeSpan ConnectDelay = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan CutPoll = TimeSpan.FromMilliseconds(250);

    public async Task<int> RunAsync(IReadOnlyList<string> args)
    {
        SshArguments parsed;
        try
        {
            parsed = SshArguments.Parse(args);
        }
        catch (FormatException error)
        {
            Error(error.Message);
            return SshMessages.Failure;
        }

        var home = context.Home;
        var alias = parsed.Destination[(parsed.Destination.LastIndexOf('@') + 1)..];
        var settings = SshSettings.Of(parsed,
            SshConfigFile.For(parsed.ConfigFile ?? Path.Combine(home, ".ssh", "config"), alias, home), home);
        var server = FakeServers.Find(context.ServersFolder, settings.HostName, settings.Port);
        if (server is null)
        {
            Error(SshMessages.UnknownHost(settings.HostName));
            return SshMessages.Failure;
        }

        var scenario = server.Scenario();
        if (await ReachAsync(scenario, settings) is { } unreachable)
        {
            Record(server, settings, "unreachable", unreachable);
            return unreachable;
        }

        if (HostKey(scenario, settings, parsed) is { } refused)
        {
            Record(server, settings, "hostKey", refused);
            return refused;
        }

        var state = server.State(context.SelfOwner);
        var login = new SshAuthentication(server, scenario, state, context.Askpass).Login(settings);
        if (!login.Through)
        {
            foreach (var line in login.Errors) Error(line);
            Record(server, settings, "denied", login.ExitCode);
            return login.ExitCode;
        }

        return await SessionAsync(server, scenario, settings, login.Method, parsed);
    }

    private async Task<int> SessionAsync(FakeServer server, ServerScenario scenario, SshSettings settings, string method,
        SshArguments parsed)
    {
        using var cut = new CancellationTokenSource();
        using var watching = new CancellationTokenSource();
        var watch = WatchAsync(server, cut, watching.Token);
        var session = new ServerSession(server, scenario, settings, method, input, output, errors,
            parsed.Terminal && !parsed.NoTerminal, cut.Token, logger) { SelfOwner = context.SelfOwner };
        try
        {
            var code = await new RemoteShell(session).RunAsync(parsed.Command);
            if (code != WrapperPlayer.Lost) return code;

            Error(SshMessages.ClosedByRemote(settings.HostName));
            return SshMessages.Failure;
        }
        catch (OperationCanceledException) when (cut.IsCancellationRequested)
        {
            Error(SshMessages.NotResponding(settings.HostName));
            return SshMessages.Failure;
        }
        finally
        {
            await watching.CancelAsync();
            await watch.ContinueWith(_ => { });
        }
    }

    /// <summary>The scenario read again while the session runs: a cut or an unreachable server ends the connection.</summary>
    private async Task WatchAsync(FakeServer server, CancellationTokenSource cut, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            await Task.Delay(CutPoll, stop);
            try
            {
                if (server.Scenario().Connection is not ServerReach.Up)
                {
                    logger.LogDebug("ssh: the scenario cut the connection to {Server}", server.Root);
                    await cut.CancelAsync();
                    return;
                }
            }
            catch (Exception error) when (error is IOException or InvalidDataException)
            {
                // The harness is writing the scenario: read it again next time.
            }
        }
    }

    private async Task<int?> ReachAsync(ServerScenario scenario, SshSettings settings)
    {
        switch (scenario.Connection)
        {
            case ServerReach.Refused:
                Error(SshMessages.Refused(settings.HostName, settings.Port));
                return SshMessages.Failure;
            case ServerReach.Unreachable or ServerReach.Cut:
                await Task.Delay(ConnectDelay);
                Error(SshMessages.TimedOut(settings.HostName, settings.Port));
                return SshMessages.Failure;
            default:
                return null;
        }
    }

    private int? HostKey(ServerScenario scenario, SshSettings settings, SshArguments parsed)
    {
        var key = scenario.HostKey;
        var kind = KnownHosts.KindOf(key);
        var pattern = KnownHosts.Pattern(settings.HostName, settings.Port);
        switch (KnownHosts.Check(settings.KnownHosts, settings.HostName, settings.Port, key))
        {
            case KnownHostCheck.Known:
                return null;
            case KnownHostCheck.Changed:
                foreach (var line in SshMessages.KeyChanged(kind, Fingerprint(key))) Error(line);
                return SshMessages.Failure;
        }

        if (settings.StrictHostKeyChecking is "accept-new" or "no" or "off" && settings.KnownHosts.Count > 0)
        {
            KnownHosts.Add(settings.KnownHosts[0], settings.HostName, settings.Port, key);
            if (!string.Equals(parsed.Option("LogLevel"), "ERROR", StringComparison.OrdinalIgnoreCase))
                Error(SshMessages.Added(pattern, kind));
            return null;
        }

        if (settings.StrictHostKeyChecking == "yes")
            foreach (var line in SshMessages.NoKnownKey(kind, pattern)) Error(line);
        else
            Error("Host key verification failed.");
        return SshMessages.Failure;
    }

    private static string Fingerprint(ScenarioHostKey key)
    {
        try
        {
            return "SHA256:" + Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(Convert.FromBase64String(key.Base64))).TrimEnd('=');
        }
        catch (FormatException)
        {
            return "SHA256:?";
        }
    }

    private static void Record(FakeServer server, SshSettings settings, string kind, int code)
    {
        server.Record(new JsonObject { ["program"] = "ssh", ["kind"] = kind, ["user"] = settings.User, ["exit"] = code });
    }

    private void Error(string line)
    {
        errors.Write(Encoding.UTF8.GetBytes(line + "\n"));
        errors.Flush();
    }
}
