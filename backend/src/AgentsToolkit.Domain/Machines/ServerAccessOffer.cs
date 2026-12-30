namespace AgentsToolkit.Domain.Machines;

/// <summary>What a server could have of this computer's: asked before an agent starts there.</summary>
/// <param name="MachineId">The server.</param>
/// <param name="Servers">The shared toolkit's MCP servers.</param>
/// <param name="Guides">How many skills, rules and subagents the shared toolkit holds.</param>
/// <param name="Memory">The shared memory is on here.</param>
/// <param name="AgentSessions">Agents may open or run others here.</param>
/// <param name="Last">The answer to the server's last question, without what is not offered any more.</param>
public sealed record ServerAccessOffer(
    string MachineId,
    IReadOnlyList<OfferedServer> Servers,
    int Guides,
    bool Memory,
    bool AgentSessions,
    ServerAccessAnswer Last)
{
    public bool Equals(ServerAccessOffer? other)
    {
        return other is not null && MachineId == other.MachineId && Servers.SequenceEqual(other.Servers) &&
               Guides == other.Guides && Memory == other.Memory && AgentSessions == other.AgentSessions &&
               Last == other.Last;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(MachineId, Servers.Count, Guides, Memory, AgentSessions);
    }
}
