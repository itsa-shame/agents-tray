namespace AgentsToolkit.Core.Services.Launch;

/// <summary>
///     What a runner's run needs of the desktop it runs on when it is focused, stopped or ends: its terminal's window
///     and the IDE that holds it. The launch service answers on a desktop; a machine without one has nothing to do.
/// </summary>
public interface IRunnerDesktop
{
    /// <summary>
    ///     macOS: closes the Terminal window of the tab on <paramref name="tty" /> once nothing runs in it (an agent's run
    ///     ended with 0); Terminal's default profile would keep it. Elsewhere the terminal closes on its own: nothing.
    /// </summary>
    void CloseTerminalWhenDone(string tty);

    /// <summary>
    ///     The terminal of an IDE launch shown by its helper, and the IDE's window of its folder brought forward by the
    ///     IDE's launcher (when this backend made the launch); false when no attached helper runs it.
    /// </summary>
    Task<bool> FocusInIdeAsync(string launchId);

    /// <summary>
    ///     The helper of an IDE launch asked to close its tab and the window that holds it (a Stop with "close the
    ///     window" chosen); false when no attached helper runs it.
    /// </summary>
    Task<bool> CloseInIdeAsync(string launchId);
}
