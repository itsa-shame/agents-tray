using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSessions;

/// <summary>
///     The command lines of a server's session (docs/remote-agents/PLAN.md, Launching): the local runner's ssh runs the
///     server's <c>attach</c>, which runs the server's <c>run</c> in the session's tmux. Every word is an id, a code or a
///     folder the tray made, so they pass any shell and IDE helper unchanged.
/// </summary>
public static class AttachCommands
{
    public const string Attach = "attach";

    /// <summary><c>attach</c>: create the session when none runs (a new launch); without it, attach only.</summary>
    public const string NewFlag = "--new";

    /// <summary>
    ///     <c>attach</c>: the local terminal draws styled underlines; tmux's client gets <c>-T usstyle</c>
    ///     (<see cref="Tmux.StyledUnderlines" />).
    /// </summary>
    public const string StyledUnderlinesFlag = "--styled-underlines";

    /// <summary>
    ///     <c>attach --new</c>: make the session and leave it, with no terminal. Its run gets the launch as its ticket, so a
    ///     prompt can be typed into it (<see cref="Detached" />).
    /// </summary>
    public const string DetachedFlag = "--detached";

    /// <summary><c>run</c> on a server, started by <c>attach</c>: the launch of the tmux session it serves.</summary>
    public const string ServerLaunchOption = "--server-launch";

    /// <summary><c>run</c> here: the server whose session the run shows (it wraps the ssh that attaches).</summary>
    public const string MachineOption = "--machine";

    /// <summary><c>run --machine --new</c>: the folder's copy on the server, where a new session starts.</summary>
    public const string ServerFolderOption = "--server-cwd";

    /// <summary>
    ///     What the local runner's ssh runs: the server's CLI (by its path in the service user's home, where ssh starts the
    ///     command, as the relay's) attaching to the launch's session, creating it in <paramref name="serverFolder" /> for a
    ///     new launch; with <paramref name="styledUnderlines" /> when the local terminal draws them.
    /// </summary>
    /// <param name="names">The server's names; null for the current ones.</param>
    public static RemoteCommand ForSsh(string launch, string? serverFolder, RunRequest request, bool styledUnderlines,
        ServerNames? names = null)
    {
        List<string> words = [(names ?? ServerNames.Current).Cli, Attach, launch];
        if (styledUnderlines) words.Add(StyledUnderlinesFlag);
        if (serverFolder is not null) words.AddRange([NewFlag, "--cwd", serverFolder]);
        words.AddRange(AgentWords(request));
        return RemoteCommand.Exec([.. words]);
    }

    /// <summary>What a server's part runs for an agent's session: <c>attach</c>, making the session of <paramref name="launch" /> detached.</summary>
    public static ProcessStartSpec Detached(string cli, string launch, RunRequest request)
    {
        return new ProcessStartSpec(cli,
            [Attach, launch, NewFlag, DetachedFlag, "--cwd", request.Folder, .. AgentWords(request)],
            ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>The server's <c>run</c> in the new session: <paramref name="cli" /> by its full path.</summary>
    /// <param name="ticketed">The launch is the run's ticket too: a prompt may be typed into its session.</param>
    public static IReadOnlyList<string> ServerRun(string cli, string launch, string folder, RunRequest request,
        bool ticketed = false)
    {
        string[] ticket = ticketed ? [TerminalCommands.TicketOption, launch] : [];
        return [cli, "run", "--cwd", folder, .. AgentWords(request), ServerLaunchOption, launch, .. ticket];
    }

    /// <summary>The agent, the subscription and what the launch adds (a configuration, a session to resume).</summary>
    public static IReadOnlyList<string> AgentWords(RunRequest request)
    {
        List<string> words = ["--agent", AgentKinds.Code(request.Agent), "--account", request.AccountId];
        if (request.ConfigId is { } config) words.AddRange(["--config", config]);
        if (request.ResumeId is { } resume) words.AddRange(["--resume", resume]);
        return words;
    }
}
