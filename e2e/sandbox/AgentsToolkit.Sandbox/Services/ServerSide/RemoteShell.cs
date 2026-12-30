using System.Globalization;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerBackend;
using AgentsToolkit.Sandbox.Services.ServerSetup;
using AgentsToolkit.Sandbox.Services.Ssh;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     The service user's (or a setup login's) shell on a fake server: the one command ssh hands it, recognised by the
///     forms the tray builds — the setup wrapper, the upload, a reporting command (<c>…; echo agents-toolkit-exit:$?</c>:
///     the root helper through sudo, a check), the CLI's <c>relay</c> and <c>attach</c>, a server terminal's command,
///     git's pack programs (also with the Windows shim's exit marker on stderr) — and played; anything else is a command
///     the server does not have (127, as sh says it).
/// </summary>
public sealed class RemoteShell(ServerSession session)
{
    /// <summary>What the Windows ssh shim appends: the command's exit code on stderr (Cli's WindowsSshShim).</summary>
    public const string ShimReport = "; printf '\\nagents-toolkit-exit:%d\\n' \"$?\" >&2";

    private const string Reporting = "; echo agents-toolkit-exit:$?";
    private const string Cli = ".local/lib/agents-toolkit/current/agents-toolkit-cli";
    private const string HelperPath = "/usr/local/lib/agents-toolkit-remote/agents-toolkit-remote";

    /// <summary>The command's exit code; <see cref="WrapperPlayer.Lost" /> when its session was cut before it reported.</summary>
    public async Task<int> RunAsync(string command)
    {
        var report = command.EndsWith(ShimReport, StringComparison.Ordinal);
        var code = await DispatchAsync(report ? command[..^ShimReport.Length] : command);
        if (report && code != WrapperPlayer.Lost)
        {
            session.Error("");
            session.Error("agents-toolkit-exit:" + code.ToString(CultureInfo.InvariantCulture));
        }

        return code;
    }

    private async Task<int> DispatchAsync(string command)
    {
        string[] words;
        try
        {
            words = ShellWords.Split(command).ToArray();
        }
        catch (FormatException error)
        {
            session.Error($"sh: 1: Syntax error: {error.Message}");
            return 2;
        }

        switch (words)
        {
            case []:
                return 0;
            case ["exec", "sh", "-c", _, "agents-toolkit-wrapper", var size, var sha, var mode]:
                return await new WrapperPlayer(session).RunAsync(int.Parse(size, CultureInfo.InvariantCulture), sha, mode == "root");
            case ["exec", "sh", "-c", _, "agents-toolkit-upload", var size, var sha, var build, var folder]:
                return await new UploadPlayer(session).RunAsync(long.Parse(size, CultureInfo.InvariantCulture), sha, build, folder);
            case ["exec", "sh", "-c", var inner] when inner.EndsWith(Reporting, StringComparison.Ordinal):
                var code = Simple(ShellWords.Split(inner[..^Reporting.Length]).ToArray());
                session.Print("agents-toolkit-exit:" + code.ToString(CultureInfo.InvariantCulture));
                return code;
            case ["exec", var cli, "relay"] when IsCli(cli):
                return await RelayAsync();
            case ["exec", var cli, "attach", .. var rest] when IsCli(cli):
                return session.State().Build is null ? Missing(cli) : await new AttachPlayer(session).RunAsync(rest);
            case ["exec", var cli, .. var rest] when IsCli(cli):
                return await CliAsync(cli, rest);
        }

        if (GitPack.Arguments(words) is { } git) return await GitPack.RunAsync(session, git);
        if (TerminalCommand.Parse(words) is { } terminal) return await TerminalCommand.RunAsync(session, terminal.Folder, terminal.Exec);

        return Simple(words);
    }

    private async Task<int> RelayAsync()
    {
        if (session.State().Build is null) return Missing(Cli);

        var backend = ServerBackends.For(session.Scenario);
        session.Record("relay", new JsonObject { ["backend"] = backend is RealServerBackend ? "real" : "played" });
        return await backend.RelayAsync(session);
    }

    /// <summary>
    ///     Any other command of the server's CLI (a test's <c>statusline</c>, <c>versions</c>): run where the real server part
    ///     runs (macOS, Linux); a played server has no CLI to run.
    /// </summary>
    private async Task<int> CliAsync(string cli, IReadOnlyList<string> words)
    {
        session.Record("cli", new JsonObject { ["command"] = words.Count > 0 ? words[0] : "" });
        if (session.State().Build is null || !ServerBackends.RealFits(session.Scenario)) return Missing(cli);

        var environment = ServerEnvironment.For(session.Server, session.Settings.HostName, session.Settings.Port, session.Terminal);
        return await ServerProcess.RunAsync(session, ServerPart.CurrentCli(session.Server), words, environment, session.Server.Home);
    }

    /// <summary>The words a reporting command runs: the root helper through the service user's rule, a check, true.</summary>
    private int Simple(string[] words)
    {
        switch (words)
        {
            case ["true"]:
                return 0;
            case ["test", "!", "-e", HelperPath]:
                return session.State().Helper ? 1 : 0;
            case ["sudo", "-n", HelperPath, .. var helper]:
                session.Record("helper", HelperSteps.Call(helper));
                if (!session.IsServiceUser || !session.State().Helper)
                {
                    session.Error("sudo: a password is required");
                    return 1;
                }

                session.Print("agents-toolkit-step: start");
                return new HelperSteps(session).Run(helper);
            default:
                session.Record("unknown", new JsonObject { ["command"] = string.Join(' ', words) });
                session.Error(SshMessages.NotFound(words.Length > 0 ? words[0] : ""));
                return SshMessages.CommandNotFound;
        }
    }

    private static bool IsCli(string word)
    {
        return word == Cli || word.EndsWith("/" + Cli, StringComparison.Ordinal);
    }

    /// <summary>The server part is not there: what sh says for a program it cannot find.</summary>
    private int Missing(string cli)
    {
        session.Error($"sh: 1: exec: {cli}: not found");
        return SshMessages.CommandNotFound;
    }
}
