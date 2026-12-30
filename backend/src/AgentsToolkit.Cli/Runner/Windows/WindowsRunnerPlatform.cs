using System.ComponentModel;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Runner.Typing;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>
///     The Windows runner: the session in a job object (<see cref="JobObject" />), its tab through
///     <see cref="ConsoleTabFocus" />. A stop ends every process of the job but the runner, which then ends as a success,
///     so Windows Terminal closes the tab (it keeps a tab whose program failed).
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsRunnerPlatform : IRunnerPlatform
{
    public IReadOnlyList<string> Can { get; } =
        [RunnerProtocol.CanFocus, RunnerProtocol.CanStop, RunnerProtocol.CanType];

    public bool Stopped => Volatile.Read(ref _stopped);

    public bool CloseWindowAsked => Volatile.Read(ref _closeWindow);

    public string? Tty => null;

    /// <summary>Rounds of ending: a process may start another while the others end; the new one is in the job too.</summary>
    private const int StopRounds = 5;

    /// <summary>The exit code of a process a stop ended.</summary>
    private const uint StoppedExitCode = 1;

    private readonly JobObject _job;
    private readonly ILogger _logger;
    private readonly PromptTyping _typing = new(new WindowsConsole());
    private bool _stopped;
    private bool _closeWindow;

    private WindowsRunnerPlatform(JobObject job, ILogger logger)
    {
        _job = job;
        _logger = logger;
    }

    public void Dispose()
    {
        _job.Dispose();
    }

    /// <summary>The runner in a job of its own, before the agent starts; null when the job cannot be made.</summary>
    public static WindowsRunnerPlatform? TryCreate(ILogger logger)
    {
        JobObject? job = null;
        try
        {
            job = JobObject.Create();
            job.AssignCurrentProcess();
            return new WindowsRunnerPlatform(job, logger);
        }
        catch (Win32Exception error)
        {
            job?.Dispose();
            logger.LogWarning("runner: no job object ({Message}); the backend stops and focuses this session itself",
                error.Message);
            return null;
        }
    }

    public RunnerFocusResult Focus(int pid)
    {
        RequireOwn(pid);
        // The terminal started the runner in the run's folder (wt -d, an IDE's terminal tab, conhost's working folder).
        return ConsoleTabFocus.Focus(new WindowsProcessInspector().ParentId, Environment.CurrentDirectory);
    }

    public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
    {
        RequireOwn(pid);
        Volatile.Write(ref _closeWindow, closeWindow);
        Volatile.Write(ref _stopped, true);
        var inspector = new WindowsProcessInspector();
        var self = Environment.ProcessId;
        var seen = new HashSet<int>();
        var ended = 0;
        for (var round = 0; round < StopRounds; round++)
        {
            var members = _job.ProcessIds();
            var spared = SessionProcesses.Spared(members, spare, inspector.ParentId);
            var targets = SessionProcesses.StopOrder(members, pid, self, spared);
            if (targets.Count == 0) break;

            foreach (var target in targets)
            {
                var first = seen.Add(target);
                if (JobObject.Terminate(target, StoppedExitCode) && first && target != pid) ended++;
            }
        }

        seen.Remove(pid);
        _logger.LogInformation("runner: stopped pid {Pid} and {Ended} of {Started} other processes of the session", pid,
            ended, seen.Count);
        return new RunnerStopResult(ended, seen.Count);
    }

    /// <summary>Through the console the runner shares with the agent.</summary>
    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        try
        {
            return _typing.Type(text, secondUnfolds, send);
        }
        catch (Win32Exception error)
        {
            throw new BackendException(BackendErrorCode.Failed, $"The console could not be used: {error.Message}");
        }
    }

    public void CloseWindow()
    {
        var closed = ConsoleTabFocus.CloseTerminalWindow();
        _logger.LogInformation("runner: {Outcome}", closed
            ? "asked Windows Terminal to close the window of its tab"
            : "no Windows Terminal window to close (the tab's window closes with the run)");
    }

    private void RequireOwn(int pid)
    {
        if (!_job.Contains(pid))
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"Process {pid} is not one of this runner's session.");
    }
}
