using System.Text.Json.Nodes;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>A tool of the tray's MCP server.</summary>
internal interface IMcpTool
{
    string Name { get; }

    /// <summary>What it does and when to use it: read by the model that calls it.</summary>
    string Description { get; }

    /// <summary>The JSON schema of its arguments.</summary>
    JsonObject InputSchema { get; }

    /// <summary>Whether it changes nothing (the client may then call it without asking).</summary>
    bool ReadOnly { get; }

    /// <summary>The answer for the model.</summary>
    /// <exception cref="BackendException">The tray refused or is not there.</exception>
    /// <exception cref="RpcException">An argument is missing or of another shape.</exception>
    /// <exception cref="McpToolException">The call cannot be done as asked.</exception>
    Task<string> CallAsync(RpcParams arguments, CancellationToken cancel);
}
