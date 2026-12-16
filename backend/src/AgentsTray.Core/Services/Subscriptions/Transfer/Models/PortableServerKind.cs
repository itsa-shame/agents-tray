namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>How an MCP server is reached.</summary>
public enum PortableServerKind
{
    /// <summary>A program the agent starts and talks to over its standard streams.</summary>
    Stdio,

    /// <summary>A Streamable HTTP address.</summary>
    Http,

    /// <summary>The older HTTP + SSE transport, which only Claude Code still takes.</summary>
    Sse
}
