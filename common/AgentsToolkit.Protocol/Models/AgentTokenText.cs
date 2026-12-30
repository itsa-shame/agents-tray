namespace AgentsToolkit.Protocol.Models;

/// <summary>A token's text for the user to copy into another program (<c>settings.agentToken</c>).</summary>
/// <param name="Token">The token itself.</param>
/// <param name="Entry">
///     The tray's MCP server with the token as JSON (<c>mcpServers</c>), the shape most programs take; empty while the
///     token allows nothing.
/// </param>
public sealed record AgentTokenText(string Token, string Entry)
{
    /// <summary>Without the token: this may end up in a log.</summary>
    public override string ToString()
    {
        return nameof(AgentTokenText);
    }
}
