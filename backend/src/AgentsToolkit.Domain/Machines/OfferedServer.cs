namespace AgentsToolkit.Domain.Machines;

/// <summary>An MCP server a server could have.</summary>
/// <param name="HasSecrets">
///     It has variables or headers, or its arguments or address look as if they held a key: they would go with it. Their
///     values are never told.
/// </param>
public sealed record OfferedServer(string Name, bool HasSecrets);
