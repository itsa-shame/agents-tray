using System.Globalization;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

/// <summary>
///     The server's exit code when Windows' own OpenSSH loses it. That ssh (9.5) fails as it exits, after the session
///     closed ("close - IO is still pending on closed socket", then an access violation or a heap corruption), so its exit
///     code is the crash's whatever the server's command ended with; a terminal that judges by it keeps a tab open after
///     a sign-in that worked. Run with <see cref="Options" />, ssh logs into a file instead of the terminal, at the level
///     that records "Exit status N" before the crash; <see cref="ExitCode" /> reads it there, <see cref="Messages" /> gives
///     what ssh would have told the person.
/// </summary>
public static class SshExitLog
{
    private const string ExitStatus = "debug1: Exit status ";

    /// <summary>The lines of the debug level that the default level does not print, and the crash's own line.</summary>
    private static readonly string[] NotMessages =
        ["debug", "OpenSSH_", "Authenticated to ", "Transferred: ", "Bytes per second: ", "close - IO is still pending"];

    /// <summary>ssh's options that put its log into <paramref name="logFile" /> at the level that records the exit status.</summary>
    public static IReadOnlyList<string> Options(string logFile)
    {
        return ["-E", logFile, "-o", "LogLevel=DEBUG1"];
    }

    /// <summary>
    ///     ssh's own code when it is one (0 to 255: the server's command's, or 255 for ssh's failure); when ssh crashed (a
    ///     Windows exception code), the server's code from the log, or the crash's when the session never got that far.
    /// </summary>
    public static int ExitCode(int sshCode, IReadOnlyList<string> log)
    {
        if (sshCode is >= 0 and <= 255) return sshCode;

        var line = log.LastOrDefault(text => text.StartsWith(ExitStatus, StringComparison.Ordinal));
        return line is not null &&
               int.TryParse(line.AsSpan(ExitStatus.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var code)
            ? code
            : sshCode;
    }

    /// <summary>What ssh says to a person at its default level: why a connection failed, that it closed.</summary>
    public static IEnumerable<string> Messages(IReadOnlyList<string> log)
    {
        return log.Where(line => line.Length > 0 &&
                                 !NotMessages.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal)));
    }

    /// <summary>The log's lines, none when ssh wrote none (it did not start) or the file cannot be read.</summary>
    public static IReadOnlyList<string> Read(string logFile)
    {
        try
        {
            return File.Exists(logFile) ? File.ReadAllLines(logFile) : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
