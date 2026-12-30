namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     What of this computer's the user lets a server have for one launch (docs/server-access/PLAN.md). Nothing is had
///     without it.
/// </summary>
/// <param name="Servers">The MCP servers of the shared toolkit, by name.</param>
/// <param name="Guides">The shared toolkit's skills, rules and subagents.</param>
/// <param name="Memory">The shared memory: a key of the server's own and the way to the store.</param>
/// <param name="AgentSessions">Its agents may open and run others there (docs/open-session/PLAN.md).</param>
public sealed record ServerAccessAnswer(IReadOnlyList<string> Servers, bool Guides, bool Memory, bool AgentSessions)
{
    public static readonly ServerAccessAnswer Nothing = new([], false, false, false);

    public bool Toolkit => Guides || Servers.Count > 0;

    public bool Equals(ServerAccessAnswer? other)
    {
        return other is not null && Guides == other.Guides && Memory == other.Memory &&
               AgentSessions == other.AgentSessions &&
               Servers.Order(StringComparer.Ordinal).SequenceEqual(other.Servers.Order(StringComparer.Ordinal));
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Guides, Memory, AgentSessions, Servers.Count);
    }

    /// <summary>What either lets it have.</summary>
    public ServerAccessAnswer With(ServerAccessAnswer other)
    {
        return new ServerAccessAnswer(Servers.Union(other.Servers, StringComparer.Ordinal).ToList(),
            Guides || other.Guides, Memory || other.Memory, AgentSessions || other.AgentSessions);
    }
}
