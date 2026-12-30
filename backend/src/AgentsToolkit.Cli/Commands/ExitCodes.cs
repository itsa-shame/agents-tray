namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     The CLI's own exit codes. Scripts and the terminals the tray opens only show them; run and switch may also return
///     the code of the program they ran.
/// </summary>
internal static class ExitCodes
{
    public const int Ok = 0;

    /// <summary>The command could not do its work.</summary>
    public const int Failed = 1;

    /// <summary>The command line is wrong: an unknown command or argument, a missing or bad value.</summary>
    public const int Usage = 2;

    /// <summary>install-statusline: the settings file already has another status line, left unchanged.</summary>
    public const int Conflict = 3;

    /// <summary>
    ///     attach on a server: the launch's tmux session is not running there (it ended), and the command was not asked to
    ///     make a new one. The local runner tells the user so.
    /// </summary>
    public const int SessionGone = 4;
}
