using System.Text.Json.Nodes;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;

/// <summary>How an agent that keeps its MCP servers in a JSON file's <c>mcpServers</c> map writes one entry.</summary>
public interface IServerJsonFormat
{
    /// <summary>Names the format in <see cref="PortableItem.Native" />.</summary>
    string Name { get; }

    /// <summary>Whether the agent can reach a server that way.</summary>
    bool Takes(PortableServerKind kind);

    /// <summary>An entry as a server; null for one of a kind no other agent has (it is not carried).</summary>
    PortableServer? Parse(string name, JsonObject entry);

    /// <summary>The entry for a server that came from another format.</summary>
    JsonObject Compose(PortableServer server);
}
