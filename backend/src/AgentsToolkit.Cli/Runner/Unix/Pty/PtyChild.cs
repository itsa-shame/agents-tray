using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static AgentsToolkit.Cli.Runner.Unix.Pty.PtyNativeMethods;

namespace AgentsToolkit.Cli.Runner.Unix.Pty;

/// <summary>
///     The process between the runner and an agent on a pseudo terminal (<c>pty-child</c>): it leads a session of its own,
///     takes the terminal as that session's and as its standard streams, and becomes the agent. .NET starts no process on
///     a terminal of one's choice by itself.
/// </summary>
[UnsupportedOSPlatform("windows")]
internal static class PtyChild
{
    /// <summary>Becomes <paramref name="program" />; returns the reason only when it could not.</summary>
    public static string Become(string terminal, IReadOnlyList<string> program)
    {
        // Fails only for a process group's leader, which has its own session's work done already.
        setsid();
        var end = OpenTerminal(terminal);
        if (end < 0) return Reason($"the terminal {terminal}");
        if (!TakeTerminal(end)) return Reason("taking the terminal");

        for (var stream = 0; stream <= 2; stream++)
            if (dup2(end, stream) < 0)
                return Reason("the standard streams");
        if (end > 2) close(end);
        // The runtime ignores SIGPIPE, and an ignored signal stays ignored in the program that follows.
        signal(SignalPipe, 0);
        execvp(program[0], [.. program, null]);
        return Reason(program[0]);
    }

    private static string Reason(string what)
    {
        return $"{what}: {Marshal.GetPInvokeErrorMessage(Marshal.GetLastPInvokeError())}";
    }
}
