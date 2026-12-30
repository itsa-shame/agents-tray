using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     The command line a server runs: ssh hands it to the login shell as one string (<c>$SHELL -c</c>), so every word is
///     quoted for a POSIX shell and nothing in it is interpreted there.
/// </summary>
/// <param name="Text">What ssh sends, as one argument.</param>
public sealed partial record RemoteCommand(string Text)
{
    /// <summary>The line a reporting command ends its output with: this, then its exit code.</summary>
    public const string ExitMarker = "agents-toolkit-exit:";

    /// <summary>The words run in place of the shell (<c>exec</c>): signals and the exit code are the program's own.</summary>
    public static RemoteCommand Exec(params string[] words)
    {
        if (words.Length == 0) throw new ArgumentException("A command needs a program.", nameof(words));

        return new RemoteCommand("exec " + ShellQuote.Join(words));
    }

    /// <summary>
    ///     A process a server's backend described (a <c>LaunchCommand</c>): its folder, its variables through <c>env</c>
    ///     (<c>-u</c> for one it removes), then the program in place of the shell. Only the server's own words: its
    ///     absolute paths, never the login shell's PATH.
    /// </summary>
    /// <exception cref="ArgumentException">A variable name that is not one, or a program that is not an absolute path.</exception>
    public static RemoteCommand Of(ProcessStartSpec spec)
    {
        if (!spec.FileName.StartsWith('/'))
            throw new ArgumentException($"Not an absolute path on the server: {spec.FileName}", nameof(spec));

        var variables = new List<string>();
        foreach (var (name, value) in spec.Environment.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            if (!VariableName().IsMatch(name)) throw new ArgumentException($"Not a variable name: {name}", nameof(spec));

            variables.AddRange(value is null ? ["-u", name] : [$"{name}={value}"]);
        }

        string[] program = [spec.FileName, .. spec.Arguments];
        var exec = variables.Count == 0
            ? "exec " + ShellQuote.Join(program)
            : "exec env " + ShellQuote.Join([.. variables, .. program]);
        return new RemoteCommand(spec.WorkingDirectory is { } folder ? $"cd {ShellQuote.Posix(folder)} && {exec}" : exec);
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

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex VariableName();
}
