using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     One logged-in ssh session on a fake server, as the command the server runs sees it: the server and its scenario,
///     the login (user, method), the session's standard streams (ssh's own: raw bytes, lines end in <c>\n</c> as a Linux
///     server writes them), whether a terminal was asked for (<c>-t</c>), and a token that fires when the scenario cuts
///     the connection. Every command a session ran is recorded in the server's <c>calls.jsonl</c>.
/// </summary>
public sealed class ServerSession(
    FakeServer server,
    ServerScenario scenario,
    SshSettings settings,
    string method,
    Stream input,
    Stream output,
    Stream errors,
    bool terminal,
    CancellationToken cut,
    ILogger logger)
{
    public FakeServer Server { get; } = server;

    public ServerScenario Scenario { get; } = scenario;

    public SshSettings Settings { get; } = settings;

    /// <summary>The login method: <c>publickey</c> or <c>password</c>.</summary>
    public string Method { get; } = method;

    public Stream Input { get; } = input;

    public Stream Output { get; } = output;

    public Stream Errors { get; } = errors;

    public bool Terminal { get; } = terminal;

    /// <summary>Fires when the scenario cuts the connection (or the server becomes unreachable) while the session runs.</summary>
    public CancellationToken Cut { get; } = cut;

    public ILogger Logger { get; } = logger;

    public string User => Settings.User;

    public bool IsServiceUser => User == ServerScenario.ServiceUser;

    /// <summary>This tray install's id (an install record of its own names it).</summary>
    public string SelfOwner { get; init; } = InstallRecordText.ForeignOwner;

    public ServerState State()
    {
        return Server.State(SelfOwner);
    }

    /// <summary>
    ///     The build the server's backend says hello with: the scenario's, else the server part's there (the build an
    ///     upload made current, or the one a test left there as an older tray's); null without either.
    /// </summary>
    public string? HelloBuild()
    {
        return Scenario.Build ?? State().Build;
    }

    public ServerState Update(Func<ServerState, ServerState> change)
    {
        return Server.Update(SelfOwner, change);
    }

    /// <summary>A line on the session's stdout.</summary>
    public void Print(string line)
    {
        Write(Output, line);
    }

    /// <summary>A line on the session's stderr.</summary>
    public void Error(string line)
    {
        Write(Errors, line);
    }

    /// <summary>The call recorded with the session's facts: who logged in how, to which server.</summary>
    public void Record(string kind, JsonObject details)
    {
        details["program"] = "ssh";
        details["kind"] = kind;
        details["user"] = User;
        details["auth"] = Method;
        details["terminal"] = Terminal;
        Server.Record(details);
    }

    private static void Write(Stream stream, string line)
    {
        var bytes = Encoding.UTF8.GetBytes(line + "\n");
        stream.Write(bytes);
        stream.Flush();
    }
}
