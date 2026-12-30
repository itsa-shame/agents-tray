using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     One run of a setup, an update or a clean: its id, its cancellation, its progress notifications and its
///     password scrubber; and how a step's ssh is run (a lost session tried again, the failure typed, every text
///     scrubbed). Cancelling kills the ssh of the step under way; a job it started on the server runs on to its end.
/// </summary>
public sealed class SetupRun : IDisposable
{
    public string Id { get; }

    public CancellationToken Cancel => _cancel.Token;

    public Func<string, string> Scrub { get; }

    private readonly CancellationTokenSource _cancel = new();
    private readonly ILogger _logger;
    private readonly Action<MachineProgress> _report;
    private readonly TimeSpan _retryPause;
    private readonly ISshRunner _ssh;

    public SetupRun(string id, Func<string, string> scrub, ISshRunner ssh, Action<MachineProgress> report,
        ILogger logger, TimeSpan? retryPause = null)
    {
        Id = id;
        Scrub = scrub;
        _ssh = ssh;
        _report = report;
        _logger = logger;
        _retryPause = retryPause ?? StepLimits.RetryPause;
    }

    public void Dispose()
    {
        _cancel.Dispose();
    }

    public void CancelRun()
    {
        try
        {
            _cancel.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The run has ended already.
        }
    }

    public void Report(SetupStep step, StepState state, AgentKind? agent = null, SetupFailure? failure = null)
    {
        _report(new MachineProgress(Id, step, state) { Agent = agent, Failure = failure });
    }

    /// <summary>
    ///     A step's ssh to its end. A session lost before the remote command reported (no exit line) is tried again up to
    ///     <see cref="StepLimits.Retries" /> times, unless ssh itself refused (host key, login).
    /// </summary>
    /// <exception cref="SetupFailedException">ssh did not get through, or the run was cancelled.</exception>
    public async Task<SshRun> SshAsync(SetupTarget target, RemoteCommand command, Func<Stream, CancellationToken, Task>? input,
        SetupStep step, StepLimits limits, AgentKind? agent = null)
    {
        for (var attempt = 0;; attempt++)
        {
            ThrowIfCancelled(step);
            var run = await _ssh.RunAsync(target.Spec(command), input, line => OnLine(step, agent, line),
                limits.Timeout, target.Label, Scrub, Cancel).ConfigureAwait(false);
            if (run.Cancelled || Cancel.IsCancellationRequested) throw Cancelled(step);
            if (run.ExitReported) return run;

            var failure = run.TimedOut
                ? new SetupFailure(SetupFailureReason.Failed, $"timed out after {limits.Timeout.TotalSeconds:0} s") { Step = step }
                : StepFailures.Connection(run, step);
            if (run.TimedOut || StepFailures.IsFinal(failure) || attempt >= limits.Retries) throw Failed(failure);

            _logger.LogWarning("setup {Run}: {Step} lost its session ({Reason}); trying again ({Attempt} of {Retries})",
                Id, step, failure.Reason, attempt + 1, limits.Retries);
            await PauseAsync(step).ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     A step script through the wrapper (as root, elevated as the login allows, or as the login itself); its output
    ///     when it ended with 0.
    /// </summary>
    /// <exception cref="SetupFailedException">ssh, sudo or the script failed, or the run was cancelled.</exception>
    public async Task<StepOutput> ScriptAsync(SetupTarget target, string script, bool asRoot, SetupStep step,
        StepLimits limits, AgentKind? agent = null)
    {
        var bytes = RootWrapper.Bytes(script);
        // Asked before ssh starts: a session that expired fails here, not inside ssh's input.
        var password = asRoot ? target.Password() : null;
        var run = await SshAsync(target, RootWrapper.Command(bytes, asRoot), async (stdin, cancel) =>
        {
            var payload = RootWrapper.Payload(password, bytes);
            try
            {
                await stdin.WriteAsync(payload, cancel).ConfigureAwait(false);
            }
            finally
            {
                Array.Clear(payload);
            }
        }, step, limits, agent).ConfigureAwait(false);
        var output = StepOutput.Of(run.Lines);
        if (asRoot && StepFailures.Elevation(run, output, step) is { } refused) throw Failed(refused);
        if (run.ExitCode != 0) throw Failed(StepFailures.Script(run, output, step));

        return output;
    }

    /// <summary>A command whose output and exit code the remote shell reports (the helper through sudo, a check).</summary>
    /// <param name="helper">The command is the root helper through <c>sudo -n</c>: a refusal before it starts is typed so.</param>
    /// <exception cref="SetupFailedException">ssh, sudo or the command failed, or the run was cancelled.</exception>
    public async Task<StepOutput> CommandAsync(SetupTarget target, RemoteCommand command, SetupStep step, StepLimits limits,
        bool helper)
    {
        var run = await SshAsync(target, command, null, step, limits).ConfigureAwait(false);
        var output = StepOutput.Of(run.Lines);
        if (helper && StepFailures.Helper(run, output, step) is { } refused) throw Failed(refused);
        if (run.ExitCode != 0) throw Failed(StepFailures.Script(run, output, step));

        return output;
    }

    /// <summary>The failure, every text in it scrubbed of the password.</summary>
    public SetupFailedException Failed(SetupFailure failure)
    {
        return new SetupFailedException(failure with { Detail = Scrub(failure.Detail) });
    }

    private SetupFailedException Cancelled(SetupStep step)
    {
        return SetupFailedException.Of(SetupFailureReason.Cancelled, step, "");
    }

    private void ThrowIfCancelled(SetupStep step)
    {
        if (Cancel.IsCancellationRequested) throw Cancelled(step);
    }

    private async Task PauseAsync(SetupStep step)
    {
        try
        {
            await Task.Delay(_retryPause, Cancel).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw Cancelled(step);
        }
    }

    /// <summary>A line of the step's own output goes to the progress list; the lines the tray reads stay here.</summary>
    private void OnLine(SetupStep step, AgentKind? agent, string line)
    {
        if (StepOutput.MarkOf(line) is not null || line.StartsWith(RemoteCommand.ExitMarker, StringComparison.Ordinal))
            return;

        _report(new MachineProgress(Id, step, StepState.Running) { Agent = agent, Output = Scrub(line) });
    }
}
