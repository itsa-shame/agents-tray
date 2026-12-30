using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner.Unix;

/// <summary>
///     The macOS and Linux runner. Its process group is the session's (<see cref="SessionProcesses.OwnsItsGroup" />: a
///     Linux terminal runs it as the leader of a session of its own; on macOS it replaces the shell of a Terminal tab,
///     whose login leads the group), and the agent and what it starts stay in that group, orphans too: a stop ends the
///     group, but the runner's ancestors, and every process below it, then the runner ends as a success. A runner whose
///     group holds other commands of the shell that ran it offers no stop. The session is brought forward by the
///     clients, which have the user's click.
/// </summary>
internal sealed class UnixRunnerPlatform : IRunnerPlatform
{
    public IReadOnlyList<string> Can { get; } = [RunnerProtocol.CanStop];

    public bool Stopped => Volatile.Read(ref _stopped);

    /// <summary>Never: each agent has a window of its own here (macOS's Terminal and iTerm2, Linux terminals).</summary>
    public bool CloseWindowAsked => false;

    public string? Tty { get; }

    /// <summary>Rounds of ending: a process may start another while the others end.</summary>
    private const int StopRounds = 5;

    private readonly ICommandRunner _commands;
    private readonly ILogger _logger;
    private bool _stopped;

    private UnixRunnerPlatform(ICommandRunner commands, string? tty, ILogger logger)
    {
        _commands = commands;
        Tty = tty;
        _logger = logger;
    }

    /// <summary>Nothing: the run's own window closes with it (the backend closes macOS Terminal's).</summary>
    public void CloseWindow()
    {
    }

    public void Dispose()
    {
    }

    /// <summary>The runner when its process group is the session's; null otherwise (the backend stops the session itself).</summary>
    public static UnixRunnerPlatform? TryCreate(ICommandRunner commands, ILogger logger)
    {
        var self = Environment.ProcessId;
        var rows = ProcessTable.Read(commands);
        if (rows.FirstOrDefault(process => process.Pid == self) is not { } row)
        {
            logger.LogWarning("runner: ps does not list this process; the backend stops this session itself");
            return null;
        }

        if (!SessionProcesses.OwnsItsGroup(rows, self))
        {
            logger.LogInformation(
                "runner: process group {Group} holds more than this session; the backend stops this session itself",
                row.Group);
            return null;
        }

        return new UnixRunnerPlatform(commands, ProcessTable.TtyOf(commands, self), logger);
    }

    public RunnerFocusResult Focus(int pid)
    {
        throw new BackendException(BackendErrorCode.InvalidArgument, $"This runner does not serve {RunnerProtocol.Focus}.");
    }

    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        throw new BackendException(BackendErrorCode.InvalidArgument, $"This runner does not serve {RunnerProtocol.Type}.");
    }

    public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
    {
        var self = Environment.ProcessId;
        var rows = ProcessTable.Read(_commands);
        if (!SessionProcesses.UnixMembers(rows, self).Contains(pid))
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"Process {pid} is not one of this runner's session.");

        Volatile.Write(ref _stopped, true);
        var seen = new HashSet<int>();
        var ended = 0;
        for (var round = 0; round < StopRounds; round++)
        {
            if (round > 0) rows = ProcessTable.Read(_commands);
            var parents = rows.ToDictionary(row => row.Pid, row => row.Parent);
            var members = SessionProcesses.UnixMembers(rows, self);
            var spared = SessionProcesses.Spared(members, spare,
                member => parents.TryGetValue(member, out var parent) ? parent : null);
            var targets = SessionProcesses.StopOrder(members, pid, self, spared);
            if (targets.Count == 0) break;

            foreach (var target in targets)
            {
                // Gone already: ps itself (listed by its own run), or a process that ended meanwhile.
                if (Kill(target) is not { } killed) continue;

                if (seen.Add(target) && killed && target != pid) ended++;
            }
        }

        seen.Remove(pid);
        _logger.LogInformation("runner: stopped pid {Pid} and {Ended} of {Started} other processes of the session", pid,
            ended, seen.Count);
        return new RunnerStopResult(ended, seen.Count);
    }

    /// <summary>SIGKILL: true when sent, false when it could not be, null when the process was gone already.</summary>
    private static bool? Kill(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            return null;
        }
        catch (Exception error) when (error is Win32Exception or NotSupportedException)
        {
            return false;
        }
    }
}
