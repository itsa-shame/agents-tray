using AgentsTray.MachineHost.Errors;
using AgentsTray.MachineHost.Launch;
using AgentsTray.MachineHost.Sessions;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.MachineHost.Local;

/// <summary>
///     This computer's sessions: a stop asks the session's runner, else ends its process tree, off the caller's thread. A
///     headless run is ended as its caller would end it, so the caller is told that it was stopped.
/// </summary>
public sealed class LocalMachineSessions(SessionStopper stopper, HeadlessRuns headless) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return BackendErrors.RunAsync(() => Task.Run(async () =>
        {
            if (headless.RunOf(stop.Pid) is not { } run) return await stopper.StopAsync(stop).ConfigureAwait(false);

            await headless.StopAsync(run).ConfigureAwait(false);
            return new SessionStopOutcome.Stopped(0, 0);
        }));
    }
}
