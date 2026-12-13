using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Runners;

/// <summary>A runner on its open connection, and the backend's requests to it (<see cref="RunnerProtocol" />).</summary>
public sealed record AttachedRunner(RunnerAttach Info, RpcConnection Connection)
{
    /// <summary>How long a runner has to select its tab: UI Automation can stall on a busy terminal.</summary>
    public static readonly TimeSpan FocusTimeout = TimeSpan.FromSeconds(3);

    /// <summary>How long a runner has to end its session's processes.</summary>
    public static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    public bool Can(string capability)
    {
        return Info.Can.Contains(capability, StringComparer.Ordinal);
    }

    /// <exception cref="BackendException">The runner refused, failed or went away.</exception>
    /// <exception cref="OperationCanceledException">It did not answer within <see cref="FocusTimeout" />.</exception>
    public async Task<RunnerFocusResult> FocusAsync(int pid, CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(FocusTimeout);
        return await Connection.CallAsync<RunnerFocusResult>(RunnerProtocol.Focus, RpcArgs.Of("pid", pid), timeout.Token)
            .ConfigureAwait(false);
    }

    /// <param name="spare">A process the runner leaves running with everything below it (the backend itself).</param>
    /// <param name="closeWindow">Close the whole window that holds the runner's tab once the run ended.</param>
    /// <exception cref="BackendException">The runner refused, failed or went away.</exception>
    /// <exception cref="OperationCanceledException">It did not answer within <see cref="StopTimeout" />.</exception>
    public async Task<RunnerStopResult> StopAsync(int pid, int spare, bool closeWindow = false)
    {
        using var timeout = new CancellationTokenSource(StopTimeout);
        return await Connection.CallAsync<RunnerStopResult>(RunnerProtocol.Stop,
            RpcArgs.Of("pid", pid, "spare", spare, "closeWindow", closeWindow), timeout.Token).ConfigureAwait(false);
    }
}
