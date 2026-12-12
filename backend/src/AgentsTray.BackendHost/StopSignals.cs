using System.Runtime.InteropServices;

namespace AgentsTray.BackendHost;

/// <summary>
///     A server's backend stops cleanly on SIGTERM (and on SIGINT, run by hand): the signal cancels the lifetime instead
///     of ending the process, so the backend lets its connections go, removes its socket and exits with 0.
/// </summary>
public sealed class StopSignals : IDisposable
{
    /// <summary>Cancelled by the first signal.</summary>
    public CancellationToken Token => _stop.Token;

    private readonly PosixSignalRegistration[] _registrations;
    private readonly CancellationTokenSource _stop = new();

    public StopSignals()
    {
        _registrations =
        [
            PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop),
            PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop)
        ];
    }

    public void Dispose()
    {
        foreach (var registration in _registrations) registration.Dispose();
        _stop.Dispose();
    }

    private void Stop(PosixSignalContext context)
    {
        context.Cancel = true;
        _stop.Cancel();
    }
}
