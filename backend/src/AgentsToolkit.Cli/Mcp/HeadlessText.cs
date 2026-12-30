using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>A headless run as its tools tell it to the model.</summary>
internal static class HeadlessText
{
    /// <summary>How long a tool waits for a run: below the shortest time limit an agent gives a tool.</summary>
    public const int WaitSeconds = 45;

    public static string Of(HeadlessRun run)
    {
        var agent = AgentKinds.DisplayName(run.Agent);
        var session = run.SessionId is { } id ? $" Its session is {id}." : "";
        return run.State switch
        {
            HeadlessState.Running =>
                $"Run {run.Id} ({agent}) is still working. Call headless_result with this id to wait for its answer, or go on with other work first.",
            HeadlessState.Done => $"Run {run.Id} ({agent}) is done.{session} Its answer:\n\n{run.Answer}",
            _ => throw new McpToolException($"Run {run.Id} ({agent}) gave no answer: {run.Error}{session}")
        };
    }
}
