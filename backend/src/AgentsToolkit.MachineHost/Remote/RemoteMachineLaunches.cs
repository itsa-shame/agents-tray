using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineLaunches(RpcConnection machine) : IMachineLaunches
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
    {
        return machine.CallAsync<OpenedSession>(MachineProtocol.LaunchesOpenSession,
            RpcArgs.Of("request", request, "prompt", prompt, "send", send));
    }

    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        return machine.CallAsync<PromptOutcome>(MachineProtocol.LaunchesPrompt, RpcArgs.Of("ticket", ticket));
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller)
    {
        return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesRunHeadless,
            RpcArgs.Of("request", request, "prompt", prompt, "caller", caller));
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesHeadlessRun,
            RpcArgs.Of("id", id, "waitSeconds", waitSeconds));
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesStopHeadless, RpcArgs.Of("id", id));
    }

    internal void Told(UntypedPrompt untyped)
    {
        PromptNotTyped?.Invoke(this, untyped);
    }
}
