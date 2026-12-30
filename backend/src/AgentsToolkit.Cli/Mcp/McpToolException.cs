namespace AgentsToolkit.Cli.Mcp;

/// <summary>A tool's call that cannot be done as asked; the message tells the model what to change.</summary>
internal sealed class McpToolException(string message) : Exception(message);
