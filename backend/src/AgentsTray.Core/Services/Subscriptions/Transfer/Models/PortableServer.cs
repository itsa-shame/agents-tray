namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     An MCP server: its name and either the program with its arguments and variables, or the address with its
///     headers. What only one agent knows about a server (time limits, tool filters, OAuth settings) is not carried:
///     <see cref="Extras" /> names it for the preview.
/// </summary>
public sealed record PortableServer(string Name, PortableServerKind Kind) : PortableItem(Name)
{
    public string Command { get; init; } = "";

    public IReadOnlyList<string> Arguments { get; init; } = [];

    /// <summary>The program's variables, in the order its agent lists them.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Environment { get; init; } = [];

    public string Url { get; init; } = "";

    public IReadOnlyList<KeyValuePair<string, string>> Headers { get; init; } = [];

    /// <summary>The settings of the entry that are not carried, by their names in its agent's file.</summary>
    public IReadOnlyList<string> Extras { get; init; } = [];
}
