using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>A server's part that opens every session and runs every agent, and keeps what it was asked.</summary>
internal sealed class PlayedLaunches : IMachineLaunches
{
    public const string Ticket = "fedcba9876543210fedcba9876543210";
    public const string RunId = "00112233445566778899aabbccddeeff";

    public List<(LaunchRequest Request, string Prompt)> Opened { get; } = [];

    public List<string> Asked { get; } = [];

    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public void Tell(UntypedPrompt untyped)
    {
        PromptNotTyped?.Invoke(this, untyped);
    }

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
    {
        Opened.Add((request, prompt));
        if (send) Asked.Add("send");
        return Task.FromResult(new OpenedSession(new LaunchOutcome.Started(Ticket), PromptOutcome.Waiting,
            "/home/agents-toolkit/.local/share/AgentsToolkit/prompts/p.md") { Ticket = Ticket });
    }

    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        Asked.Add("prompt " + ticket);
        return Task.FromResult(PromptOutcome.Typed);
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller)
    {
        Opened.Add((request, prompt));
        Asked.Add("run for " + caller);
        return Task.FromResult(Run(HeadlessState.Running));
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        Asked.Add($"result {id} {waitSeconds}");
        return Task.FromResult(Run(HeadlessState.Done) with { Answer = "42" });
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        Asked.Add("stop " + id);
        return Task.FromResult(Run(HeadlessState.Stopped));
    }

    private static HeadlessRun Run(HeadlessState state)
    {
        return new HeadlessRun(RunId, AgentKind.Claude, "main", "/p", DateTimeOffset.UnixEpoch, state);
    }
}
