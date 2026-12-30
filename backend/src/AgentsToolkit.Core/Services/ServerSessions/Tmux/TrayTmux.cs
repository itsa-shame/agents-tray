using AgentsToolkit.Core.Paths;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSessions.Tmux;

/// <summary>
///     The tray's own tmux on a server (docs/remote-agents/PLAN.md, decision 13): its socket and configuration under the
///     server part's data folder (0700), never the user's tmux, never <c>/run/user</c> (gone when nothing of the user
///     runs) or <c>/tmp</c> (age-cleaned) (S6). One tmux session per launch, named by the launch id; the command lines
///     here are tmux's arguments, every client with <c>-u</c> (UTF-8 whatever the login's locale).
/// </summary>
/// <param name="Folder">The tmux folder: <c>&lt;data&gt;/tmux</c>.</param>
public sealed record TrayTmux(string Folder)
{
    /// <summary>tmux, found on the server's PATH (the setup installs it).</summary>
    public const string Program = "tmux";

    /// <summary>The server's socket.</summary>
    public string Socket => Path.Combine(Folder, "sessions");

    public string ConfigFile => Path.Combine(Folder, "tmux.conf");

    public static TrayTmux For(AppPaths paths)
    {
        return new TrayTmux(Path.Combine(paths.DataDir, "tmux"));
    }

    /// <summary>Exit 0 when the session runs (an exact name: <c>=</c>), 1 when it does not or no server runs.</summary>
    public ProcessStartSpec HasSession(string session)
    {
        return Spec(["-S", Socket, "has-session", "-t", "=" + session]);
    }

    /// <summary>Exit 0 while the tray's tmux server runs (it has a session), else 1.</summary>
    public ProcessStartSpec ListSessions()
    {
        return Spec(["-S", Socket, "list-sessions"]);
    }

    /// <summary>
    ///     A new session running <paramref name="program" /> in <paramref name="folder" />, attached to this terminal: the
    ///     first screen has the terminal's size. Starts the tmux server with the tray's configuration when none runs.
    ///     <paramref name="styledUnderlines" />: this terminal draws them (<see cref="StyledUnderlines" />).
    /// </summary>
    public ProcessStartSpec NewSession(string session, string folder, IReadOnlyList<string> program,
        bool styledUnderlines = false)
    {
        return Spec([.. Client(styledUnderlines), "-S", Socket, "-f", ConfigFile, "new-session", "-s", session, "-c",
            folder, "--", .. program]);
    }

    /// <summary>
    ///     A new session no terminal shows yet, as wide and high as a usual window: the agent draws for that size until the
    ///     first terminal attaches.
    /// </summary>
    public ProcessStartSpec NewDetachedSession(string session, string folder, IReadOnlyList<string> program)
    {
        return Spec([.. Client(false), "-S", Socket, "-f", ConfigFile, "new-session", "-d", "-x", "160", "-y", "50", "-s",
            session, "-c", folder, "--", .. program]);
    }

    /// <summary>This terminal attached to the running session.</summary>
    public ProcessStartSpec Attach(string session, bool styledUnderlines = false)
    {
        return Spec([.. Client(styledUnderlines), "-S", Socket, "attach-session", "-t", "=" + session]);
    }

    /// <summary>A running server reads the configuration again (the tray wrote a new one).</summary>
    public ProcessStartSpec Reload()
    {
        return Spec(["-S", Socket, "source-file", ConfigFile]);
    }

    /// <summary>A client's own flags: UTF-8, and the styled underlines its terminal draws (tmux's <c>-T</c>, 3.2+).</summary>
    private static IReadOnlyList<string> Client(bool styledUnderlines)
    {
        return styledUnderlines ? ["-T", StyledUnderlines.Feature, "-u"] : ["-u"];
    }

    private static ProcessStartSpec Spec(IReadOnlyList<string> arguments)
    {
        return new ProcessStartSpec(Program, arguments, ProcessStartSpec.NoEnvironment, null);
    }
}
