using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     A server's sessions and headless runs for agents: each call goes to its part, whose request names no machine. What
///     it tells late (<see cref="PromptNotTyped" />) comes through the server's connection instead, whoever asked.
/// </summary>
internal sealed class ServerMachineLaunches(ServerMachineHost server) : IMachineLaunches
{
    /// <summary>Longer than the longest wait a call may ask for (60 s).</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(90);

    /// <summary>Never raised here: <see cref="MachineLinks.PromptNotTyped" />.</summary>
    public event EventHandler<UntypedPrompt>? PromptNotTyped
    {
        add { }
        remove { }
    }

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
    {
        return server.AskAsync((machine, _) => machine.Launches.OpenSessionAsync(Unstamp(request), prompt, send), Limit);
    }

    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        return server.AskAsync((machine, _) => machine.Launches.PromptAsync(ticket), Limit);
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller)
    {
        return server.AskAsync((machine, _) => machine.Launches.RunHeadlessAsync(Unstamp(request), prompt, caller), Limit);
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        return server.AskAsync((machine, _) => machine.Launches.HeadlessRunAsync(id, waitSeconds), Limit);
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        return server.AskAsync((machine, _) => machine.Launches.StopHeadlessAsync(id), Limit);
    }

    private static LaunchRequest Unstamp(LaunchRequest request)
    {
        return request with { MachineId = null };
    }
}
