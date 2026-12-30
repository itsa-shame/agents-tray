using System.Globalization;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

/// <summary>
///     How a step's ssh ended (<see cref="SshProcess.RunStreamingAsync" />): the exit code the output's last line named
///     when it named one (<see cref="ExitReported" />), else ssh's own; the output's lines without that last one; ssh's
///     last lines on stderr.
/// </summary>
/// <param name="ExitCode">The remote command's exit code when reported, else ssh's (255 for its own failures, -1 unread).</param>
/// <param name="ExitReported">Whether the remote command got to print its exit code: false when ssh failed or the session was lost.</param>
/// <param name="TimedOut">ssh was killed after its time ran out.</param>
/// <param name="Cancelled">ssh was killed because the run was cancelled.</param>
public sealed record SshRun(
    int ExitCode,
    bool ExitReported,
    IReadOnlyList<string> Lines,
    string Errors,
    bool TimedOut,
    bool Cancelled)
{
    /// <summary>The run, its exit code read from the last line when the remote command printed one.</summary>
    public static SshRun Of(int sshExitCode, IReadOnlyList<string> lines, string errors, bool timedOut, bool cancelled)
    {
        var last = lines.Count - 1;
        while (last >= 0 && lines[last].Trim().Length == 0) last--;
        if (last >= 0 && lines[last].StartsWith(RemoteCommand.ExitMarker, StringComparison.Ordinal) &&
            int.TryParse(lines[last].AsSpan(RemoteCommand.ExitMarker.Length).Trim(), NumberStyles.None,
                CultureInfo.InvariantCulture, out var code))
            return new SshRun(code, true, lines.Take(last).ToList(), errors, timedOut, cancelled);

        return new SshRun(sshExitCode, false, lines, errors, timedOut, cancelled);
    }
}
