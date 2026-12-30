namespace AgentsToolkit.Cli.Mcp;

/// <summary>What the tools ask: the tray's backend on this computer, or on a server that server's part.</summary>
internal interface ITray
{
    /// <summary>A connection for one tool call.</summary>
    /// <exception cref="McpToolException">Nothing of the tray runs here, or it is of another version.</exception>
    Task<ITrayLink> OpenAsync(CancellationToken cancel);
}
