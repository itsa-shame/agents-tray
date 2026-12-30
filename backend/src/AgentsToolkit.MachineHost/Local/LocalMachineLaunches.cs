using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This machine's sessions and headless runs for agents, as far as its settings allow them.</summary>
public sealed class LocalMachineLaunches : IMachineLaunches
{
    private const int MaxWaitSeconds = 60;

    private readonly HeadlessRuns _headless;
    private readonly SessionOpener _open;
    private readonly OpenedSessions _opened;
    private readonly AppState _state;

    public LocalMachineLaunches(OpenedSessions opened, HeadlessRuns headless, SessionOpener open, AppState state)
    {
        _opened = opened;
        _headless = headless;
        _open = open;
        _state = state;
        _opened.PromptNotTyped += untyped => PromptNotTyped?.Invoke(this, untyped);
    }

    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt)
    {
        RequireOpen(_state.Config.AgentSessions);
        return _opened.OpenAsync(request, prompt, _open);
    }

    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        return _opened.PromptAsync(ticket);
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller)
    {
        RequireHeadless(_state.Config.AgentSessions);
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

    /// <exception cref="BackendException">The user has not allowed it.</exception>
    public static void RequireOpen(AgentSessions allowed)
    {
        Require(allowed.Open, "open sessions of other agents");
    }

    /// <exception cref="BackendException">The user has not allowed it.</exception>
    public static void RequireHeadless(AgentSessions allowed)
    {
        Require(allowed.Headless, "run other agents without a terminal");
    }

    /// <summary>An agent's entry may still name a tool the user has turned off.</summary>
    private static void Require(bool allowed, string what)
    {
        if (!allowed)
            throw new BackendException(BackendErrorCode.Unsupported,
                $"The user has not allowed agents to {what} (the tray's settings, Agents > MCP server).");
    }
}
