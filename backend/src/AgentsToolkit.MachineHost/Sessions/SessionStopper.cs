using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Sessions;

/// <summary>
///     Stops a session: checks that its process is still the one the card showed, then asks its runner (the CLI that
///     started it from the tray), which ends everything the session started and lets its terminal close. Without a runner
///     that can, it takes the whole tree from one snapshot before anything ends (ProcessTree; W4), ends the session's
///     process, then the processes it started.
/// </summary>
public sealed class SessionStopper(HostOs os, RunnerActions runners, ILogger<SessionStopper> logger)
{
    public async Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        if (!ProcessProbes.For(os).IsAlive(stop.Pid, stop.ProcStart, stop.StartedAt))
            return new SessionStopOutcome.NotRunning();

        return await runners.StopAsync(stop).ConfigureAwait(false) ?? StopTree(stop);
    }

    private SessionStopOutcome StopTree(SessionStop stop)
    {
        var order = ProcessTree.KillOrder(stop.Pid, ProcessSnapshot(), Environment.ProcessId);
        try
        {
            using var process = Process.GetProcessById(stop.Pid);
            process.Kill();
        }
        catch (ArgumentException)
        {
            // It ended on its own meanwhile.
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            logger.LogError(error, "stop: pid {Pid}", stop.Pid);
            return new SessionStopOutcome.Failed(error.Message);
        }

        var ended = order.Skip(1).Count(EndProcess);
        logger.LogInformation("stop: terminated pid {Pid} ({SessionId}) and {Ended} of {Started} processes it started",
            stop.Pid, stop.SessionId ?? "?", ended, order.Count - 1);
        return new SessionStopOutcome.Stopped(ended, order.Count - 1);
    }

    /// <summary>Every process with its parent and start, for <see cref="ProcessTree" />.</summary>
    private IReadOnlyList<ProcessNode> ProcessSnapshot()
    {
        var inspector = ProcessInspectors.For(os);
        var nodes = new List<ProcessNode>();
        foreach (var process in Process.GetProcesses())
            using (process)
            {
                nodes.Add(new ProcessNode(process.Id, inspector.ParentId(process.Id), StartOf(process)));
            }

        return nodes;
    }

    private static DateTime? StartOf(Process process)
    {
        try
        {
            return process.StartTime.ToUniversalTime();
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Ends one process of a stopped session's tree; false when it was gone already or could not be ended.</summary>
    private bool EndProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            logger.LogError(error, "stop: pid {Pid} (started by the session)", pid);
            return false;
        }
    }
}
