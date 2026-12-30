using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.MachineHost.Launch;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This machine's sessions and headless runs for agents, as far as its settings allow them.</summary>
/// <remarks>On the user's computer the caller has checked the agent's own token; here stands what any token allows.</remarks>
public sealed class LocalMachineLaunches : IMachineLaunches
{
    private const int MaxWaitSeconds = 60;

    private readonly HeadlessRuns _headless;
    private readonly SessionOpener _open;
    private readonly OpenedSessions _opened;
    private readonly Func<AgentSessions> _allowed;

    /// <param name="allowed">What agents on this machine may do now (<see cref="LocalMachineOptions.AgentsMay" />).</param>
    public LocalMachineLaunches(OpenedSessions opened, HeadlessRuns headless, SessionOpener open,
        Func<AgentSessions> allowed)
    {
        _opened = opened;
        _headless = headless;
        _open = open;
        _allowed = allowed;
        _opened.PromptNotTyped += untyped => PromptNotTyped?.Invoke(this, untyped);
    }

    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
    {
        AgentPermissions.RequireOpen(_allowed(), send);
        return _opened.OpenAsync(request, prompt, send, _open);
    }

    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        return _opened.PromptAsync(ticket);
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller)
    {
        AgentPermissions.RequireHeadless(_allowed());
        return BackendErrors.Now(() => _headless.Start(request, prompt, caller));
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        return _headless.GetAsync(id, TimeSpan.FromSeconds(Math.Clamp(waitSeconds, 0, MaxWaitSeconds)));
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        return _headless.StopAsync(id);
    }
}
