using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Remote.Models;

/// <summary>
///     The command line a server runs: ssh hands it to the login shell as one string (<c>$SHELL -c</c>), so every word is
///     quoted for a POSIX shell and nothing in it is interpreted there.
/// </summary>
/// <param name="Text">What ssh sends, as one argument.</param>
public sealed record RemoteCommand(string Text)
{
    /// <summary>The line a reporting command ends its output with: this, then its exit code.</summary>
    public const string ExitMarker = "agents-tray-exit:";

    /// <summary>The words run in place of the shell (<c>exec</c>): signals and the exit code are the program's own.</summary>
    public static RemoteCommand Exec(params string[] words)
    {
        if (words.Length == 0) throw new ArgumentException("A command needs a program.", nameof(words));

        return new RemoteCommand("exec " + ShellQuote.Join(words));
    }

    /// <summary>
    ///     The words run by <c>sh</c>, which then prints <see cref="ExitMarker" /> and their exit code as the last line:
    ///     the Windows client sometimes crashes at its exit after the session ended, which loses the exit code it would
    ///     have passed on (<c>SshProcess.RunAsync</c> reads the line instead). Whatever the login shell, the words run in
    ///     sh.
    /// </summary>
    public static RemoteCommand Reporting(params string[] words)
    {
        if (words.Length == 0) throw new ArgumentException("A command needs a program.", nameof(words));

        return new RemoteCommand("exec sh -c " + ShellQuote.Posix($"{ShellQuote.Join(words)}; echo {ExitMarker}$?"));
    }
}
