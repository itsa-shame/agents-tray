using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Clients.Backends;

/// <summary>
///     What a backend answered for one turn: the reply's text, the context's tokens it reported, and the limits it sent
///     (in the shape each agent hands on: Claude's <c>rate_limits</c>, Codex's <c>rate_limits</c>, agy's <c>quota</c>).
///     <see cref="Status" /> is the HTTP status, 0 when nothing was sent (no hub).
/// </summary>
public sealed record TurnReply(int Status, string Text, long? UsedTokens, JsonObject? Limits)
{
    public static TurnReply Offline(string text, long usedTokens)
    {
        return new TurnReply(0, text, usedTokens, null);
    }
}
