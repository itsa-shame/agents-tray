using AgentsTray.Core.IO;

namespace AgentsTray.Cli.Commands;

/// <summary>Where a command runs, which decides what it does with the terminal.</summary>
internal enum CommandWindow
{
    /// <summary>
    ///     Run by an agent with the session's state on stdin (the status line): writes only to the log file, because the
    ///     agent shows the command's output as the status line.
    /// </summary>
    None,

    /// <summary>
    ///     Run by a script or by hand: prints its lines and exits, without .NET's terminal setup and its escape sequences
    ///     (<see cref="PlainConsole" />).
    /// </summary>
    Lines,

    /// <summary>
    ///     The terminal tab the tray opened for an agent: Ctrl+C belongs to the agent, the tab closes with it, and stays
    ///     open after a failure until Enter.
    /// </summary>
    AgentTab,

    /// <summary>
    ///     A terminal the tray opened for a switch, an install or an uninstall: Ctrl+C belongs to the tool, and the window
    ///     stays open until Enter.
    /// </summary>
    ToolWindow
}
