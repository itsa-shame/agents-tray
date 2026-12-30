using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost;

namespace AgentsToolkit.Backend.Tests;

/// <summary>A machine whose agents may do nothing with others; a test can still say that a prompt was not typed.</summary>
internal sealed class NoLaunches : IMachineLaunches
{
    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public void Tell(UntypedPrompt untyped)
    {
        PromptNotTyped?.Invoke(this, untyped);
    }

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send) => throw NotAsked();

    public Task<PromptOutcome> PromptAsync(string ticket) => throw NotAsked();

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller) => throw NotAsked();

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds) => throw NotAsked();

    public Task<HeadlessRun> StopHeadlessAsync(string id) => throw NotAsked();

    private static InvalidOperationException NotAsked() => new("Not asked in these tests.");
}
