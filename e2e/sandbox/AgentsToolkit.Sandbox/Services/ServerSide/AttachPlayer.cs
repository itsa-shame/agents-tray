using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerBackend;
using AgentsToolkit.Sandbox.Services.ServerSetup;
using AgentsToolkit.Sandbox.Services.Ssh;
using AgentsToolkit.Sandbox.Services.Tmux;
using AgentsToolkit.Sandbox.Services.Tmux.Models;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     The server CLI's <c>attach &lt;launch&gt; [--new --cwd &lt;folder&gt;] &lt;agent words&gt;</c> on a fake server
///     (Cli's AttachCommand), played: the real one needs a pseudo terminal, which the sandbox's terminals do not give
///     (RemoteSessionsTests runs it for real). Refused without <c>ssh -t</c>; joins the launch's session of the tmux
///     stand-in, or with <c>--new</c> creates it, running what the real one runs — the server's <c>run --cwd … --server-launch
///     &lt;launch&gt;</c> where a real backend serves the server, else the agent's stand-in in the folder; exit 4 for a
///     session that is gone; 0 when the session ends or is detached; ssh's 255 when the connection is cut.
/// </summary>
public sealed class AttachPlayer(ServerSession session)
{
    public const int SessionGone = 4;

    private const string NewFlag = "--new";

    /// <summary>The local terminal draws styled underlines: the real attach gives its tmux client <c>-T usstyle</c>.</summary>
    private const string StyledUnderlinesFlag = "--styled-underlines";

    public async Task<int> RunAsync(IReadOnlyList<string> words)
    {
        var launch = words.Count > 0 ? words[0] : "";
        var rest = words.Skip(1).ToList();
        var create = rest.Contains(NewFlag);
        var styled = rest.Contains(StyledUnderlinesFlag);
        var folder = Arguments.ValueAfter(rest, "--cwd");
        var agent = Arguments.ValueAfter(rest, "--agent") ?? "claude";
        var account = Arguments.ValueAfter(rest, "--account") ?? "main";
        session.Record("attach", new JsonObject
        {
            ["launch"] = launch, ["new"] = create, ["agent"] = agent, ["account"] = account, ["styledUnderlines"] = styled
        });
        if (!session.Terminal)
        {
            session.Error("agents-toolkit: attach needs a terminal: run it through ssh -t.");
            return 1;
        }

        var store = TmuxStore.For(session.Server);
        if (store.Find(launch) is null)
        {
            if (!create || folder is null)
            {
                session.Error($"agents-toolkit: The session {launch} is not running on this server any more.");
                return SessionGone;
            }

            store.New(launch, folder, Start(launch, folder, agent, rest), TmuxHost.Executable(session.Server), agent, account,
                ServerEnvironment.For(session.Server, session.Settings.HostName, session.Settings.Port, true));
        }

        try
        {
            await new TmuxClient(store, launch).RunAsync(session.Output, session.Input, session.Cut);
            return 0;
        }
        catch (OperationCanceledException)
        {
            session.Error(SshMessages.NotResponding(session.Settings.HostName));
            return SshMessages.Failure;
        }
    }

    /// <summary>What the new session runs: the server's run (a real backend), else the agent's stand-in.</summary>
    private TmuxStart Start(string launch, string folder, string agent, IReadOnlyList<string> rest)
    {
        var server = session.Server;
        var environment = ServerEnvironment.For(server, session.Settings.HostName, session.Settings.Port, true);
        var onDisk = server.OnDisk(folder);
        Directory.CreateDirectory(onDisk);
        if (ServerBackends.RealFits(session.Scenario))
            return new TmuxStart(ServerPart.CurrentCli(server), ["run", "--cwd", folder, .. AgentWords(rest), "--server-launch", launch],
                onDisk, environment);

        var resume = Arguments.ValueAfter(rest, "--resume");
        IReadOnlyList<string> arguments = resume is null ? [] : agent switch
        {
            "codex" => ["resume", resume],
            "antigravity" => ["--conversation", resume],
            _ => ["--resume", resume]
        };
        var command = agent == "antigravity" ? "agy" : agent;
        return new TmuxStart(AgentInstall.LauncherOf(server.Home, command), arguments, onDisk, environment);
    }

    /// <summary>The agent words of attach's command line, passed to the server's run as the real attach does.</summary>
    private static IEnumerable<string> AgentWords(IReadOnlyList<string> rest)
    {
        for (var i = 0; i < rest.Count; i++)
        {
            if (rest[i] is NewFlag or StyledUnderlinesFlag) continue;
            if (rest[i] is "--cwd")
            {
                i++;
                continue;
            }

            yield return rest[i];
        }
    }
}
