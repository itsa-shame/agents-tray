namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>
///     How one step misbehaves: it fails with an exit code, a refusal (<c>agents-toolkit-refused:</c>) and stderr; its ssh
///     session is cut before it reports, a number of times (the same job then finishes); or it takes a while.
/// </summary>
public sealed record ScenarioStep
{
    public static ScenarioStep Plain { get; } = new();

    public int? FailExit { get; init; }

    public string? FailRefused { get; init; }

    public string? FailError { get; init; }

    public int CutTimes { get; init; }

    public int DelayMs { get; init; }
}
