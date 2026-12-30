using System.Diagnostics;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Runners;

/// <summary>
///     What the backend asks a session's runner to do, and what it does when a runner's run ends. A session without a
///     runner (started outside the tray, or by the CLI of a version before runners), or whose runner refuses, fails or
///     does not answer, is not handled here: the caller falls back to its own way.
/// </summary>
/// <param name="stopAction">The Stop setting now: close the agent's tab, or the whole window that holds it.</param>
public sealed class RunnerActions(
    RunnerRegistry registry,
    IRunnerDesktop desktop,
    Func<StopAction> stopAction,
    ILogger<RunnerActions> logger)
{
    /// <summary>
    ///     A runner's last request (<see cref="RunnerProtocol.End" />): a run that ended with 0 (the agent's own end, or a
    ///     stop) closes its terminal where the terminal keeps it (macOS's Terminal); a failed one keeps its last output.
    /// </summary>
    public void Ended(RpcConnection connection, int exitCode, bool stopped)
    {
        var runner = registry.InfoOf(connection);
        logger.LogInformation("runner pid {Pid}: {Agent} pid {AgentPid} ended with {ExitCode}{Stopped}", runner?.Pid,
            runner?.Agent, runner?.AgentPid, exitCode, stopped ? " (stopped)" : "");
        if (exitCode == 0 && runner?.Tty is { } tty) desktop.CloseTerminalWhenDone(tty);
    }

    /// <summary>
    ///     A session in an IDE's terminal (its runner came from an IDE launch): the IDE's helper shows its tab and the IDE's
    ///     launcher brings the folder's window forward. Else the runner selects its own tab.
    /// </summary>
    public Task<SessionFocusOutcome> FocusAsync(int pid, CancellationToken cancel)
    {
        return registry.Find(pid, null) is { } runner
            ? FocusWithAsync(runner, pid, cancel)
            : Task.FromResult(SessionFocusOutcome.NotHandled);
    }

    /// <summary>
    ///     A server's session through the local runner that shows it (docs/remote-agents/PLAN.md, Launching): its tab or
    ///     IDE terminal as for a session here; where the runner cannot select it (macOS, Linux), the client is named the
    ///     runner's process to bring its terminal forward itself.
    /// </summary>
    public async Task<SessionFocusOutcome> FocusRemoteAsync(string machineId, string launch, CancellationToken cancel)
    {
        if (registry.FindRemote(machineId, launch, null) is not { } runner) return SessionFocusOutcome.NotHandled;

        var outcome = await FocusWithAsync(runner, runner.Info.AgentPid, cancel).ConfigureAwait(false);
        return outcome.Handled ? outcome : outcome with { LocalPid = runner.Info.Pid };
    }

    /// <summary>
    ///     After a server's session was stopped there: the local runner that showed it ends as a success (its tab closes),
    ///     its ssh ended if it is still there. Nothing when no runner shows it.
    /// </summary>
    public async Task StopRemoteAsync(string machineId, string launch)
    {
        if (registry.FindRemote(machineId, launch, RunnerProtocol.CanStop) is not { } runner) return;

        try
        {
            var closeWindow = stopAction() == StopAction.CloseWindow;
            await runner.StopAsync(runner.Info.AgentPid, Environment.ProcessId, closeWindow).ConfigureAwait(false);
            logger.LogInformation("stop: the local runner (pid {Runner}) of server {Machine}'s session {Launch} ends",
                runner.Info.Pid, machineId, launch);
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException)
        {
            // Its ssh ends by itself once the server's tmux session went.
            logger.LogWarning("stop: the local runner (pid {Runner}) of session {Launch} did not take the stop: {Message}",
                runner.Info.Pid, launch, error.Message);
        }
    }

    private async Task<SessionFocusOutcome> FocusWithAsync(AttachedRunner found, int pid, CancellationToken cancel)
    {
        if (found is { Info.Launch: { } launch } inIde)
        {
            // The helper shows the tab; the runner names the IDE's window, which the client brings forward.
            var asked = await desktop.FocusInIdeAsync(launch).ConfigureAwait(false);
            var window = inIde.Info.Can.Contains(RunnerProtocol.CanFocus, StringComparer.Ordinal)
                ? await WindowOfAsync(inIde, pid, cancel).ConfigureAwait(false)
                : null;
            logger.LogInformation("focus: pid {Pid} in an IDE (runner pid {Runner}, launch {Launch}): {Result}, window {Window}",
                pid, inIde.Info.Pid, launch, asked ? "asked its helper" : "not asked", (object?)window ?? "none");
            if (asked || window is not null) return new SessionFocusOutcome(true, window);
        }

        if (!found.Info.Can.Contains(RunnerProtocol.CanFocus, StringComparer.Ordinal)) return SessionFocusOutcome.NotHandled;

        var runner = found;
        var watch = Stopwatch.StartNew();
        try
        {
            var result = await runner.FocusAsync(pid, cancel).ConfigureAwait(false);
            logger.LogInformation("focus: pid {Pid} through its runner (pid {Runner}): {Result}, window {Window}, in {Ms} ms",
                pid, runner.Info.Pid, result.Selected ? "tab selected" : "no tab selected",
                (object?)result.Window ?? "none", watch.ElapsedMilliseconds);
            return new SessionFocusOutcome(result.Selected || result.Window is not null, result.Window);
        }
        catch (BackendException error)
        {
            logger.LogWarning("focus: the runner (pid {Runner}) of pid {Pid} could not: {Message}", runner.Info.Pid, pid,
                error.Message);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            logger.LogWarning("focus: the runner (pid {Runner}) of pid {Pid} did not answer within {Seconds} s",
                runner.Info.Pid, pid, AttachedRunner.FocusTimeout.TotalSeconds);
        }

        return SessionFocusOutcome.NotHandled;
    }

    /// <summary>The window the runner names (an IDE's, for a run in its terminal); null when it names none or fails.</summary>
    private async Task<long?> WindowOfAsync(AttachedRunner runner, int pid, CancellationToken cancel)
    {
        try
        {
            return (await runner.FocusAsync(pid, cancel).ConfigureAwait(false)).Window;
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException && !cancel.IsCancellationRequested)
        {
            logger.LogWarning("focus: the runner (pid {Runner}) named no window: {Message}", runner.Info.Pid, error.Message);
            return null;
        }
    }

    /// <summary>
    ///     The runner's stop of the session; null when no runner did it (the caller ends the process tree itself). With
    ///     "close the window" chosen, a session of an IDE launch has its helper close the IDE's window (asked before the
    ///     agent ends, so the helper still knows the launch), and the runner closes Windows Terminal's window.
    /// </summary>
    public async Task<SessionStopOutcome?> StopAsync(SessionStop stop)
    {
        if (registry.Find(stop.Pid, RunnerProtocol.CanStop) is not { } runner) return null;

        var closeWindow = stopAction() == StopAction.CloseWindow;
        // The helper closes the IDE's window first (that ends the agent too); the runner then ends what still runs.
        if (closeWindow && runner.Info.Launch is { } launch) await desktop.CloseInIdeAsync(launch).ConfigureAwait(false);
        try
        {
            var result = await runner.StopAsync(stop.Pid, Environment.ProcessId, closeWindow).ConfigureAwait(false);
            logger.LogInformation(
                "stop: terminated pid {Pid} ({SessionId}) and {Ended} of {Started} processes it started, through its runner (pid {Runner})",
                stop.Pid, stop.SessionId ?? "?", result.Ended, result.Started, runner.Info.Pid);
            return new SessionStopOutcome.Stopped(result.Ended, result.Started);
        }
        catch (BackendException error)
        {
            logger.LogWarning("stop: the runner (pid {Runner}) of pid {Pid} could not ({Message}); ending its tree here",
                runner.Info.Pid, stop.Pid, error.Message);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("stop: the runner (pid {Runner}) of pid {Pid} did not answer within {Seconds} s; ending its tree here",
                runner.Info.Pid, stop.Pid, AttachedRunner.StopTimeout.TotalSeconds);
        }

        return null;
    }
}
