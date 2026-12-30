using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Services.Agy.Models;

/// <summary>What an emulated agy session is at a moment; each change makes a new one, and the status line hears of it.</summary>
/// <param name="State"><c>initializing</c>, <c>idle</c>, <c>working</c>, <c>tool_use</c>… as agy reports agent_state.</param>
/// <param name="Quota">The status line's <c>quota</c> map (bucket → remaining fraction, reset), from the backend.</param>
public sealed record AgyStatus(
    string State,
    string? Title,
    string Model,
    string ModelName,
    long UsedTokens,
    long ContextWindow,
    JsonObject? Quota,
    string? PlanTier,
    bool ConfirmationPending)
{
    public static AgyStatus Initial { get; } =
        new("initializing", null, DefaultModel, DefaultModelName, 0, DefaultWindow, null, null, false);

    public const string DefaultModel = "gemini-3-pro";
    public const string DefaultModelName = "Gemini 3 Pro";
    public const long DefaultWindow = 1_048_576;
}
