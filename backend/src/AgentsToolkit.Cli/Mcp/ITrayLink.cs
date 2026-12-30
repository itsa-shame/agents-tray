using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>An open connection to what <see cref="ITray" /> reaches.</summary>
internal interface ITrayLink : IAsyncDisposable
{
    Targets Targets { get; }

    /// <summary>The session with what became of its prompt, or that it still waits after 45 s.</summary>
    Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt);

    Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt);

    Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds);

    Task<HeadlessRun> StopHeadlessAsync(string id);
}
