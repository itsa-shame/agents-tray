using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Services.Claude.Models;

/// <summary>What an emulated Claude session is at a moment; each change makes a new state.</summary>
/// <param name="Status"><c>idle</c> or <c>busy</c>, as Claude Code writes it to its session file.</param>
/// <param name="Name">A name the user gave the session (<c>/rename</c>); null for none.</param>
/// <param name="UsedTokens">The context's tokens after the last reply.</param>
/// <param name="Limits">The <c>rate_limits</c> object the status line gets, as the backend last reported them.</param>
public sealed record ClaudeState(
    string Status,
    string Model,
    string? Name,
    long UsedTokens,
    long ContextWindow,
    JsonObject? Limits,
    string? LastUuid)
{
    public static ClaudeState Initial { get; } = new("idle", DefaultModel, null, 0, DefaultWindow, null, null);

    public const string DefaultModel = "claude-sonnet-4-5";
    public const long DefaultWindow = 200_000;
}
