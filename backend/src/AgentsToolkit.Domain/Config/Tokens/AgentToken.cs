namespace AgentsToolkit.Domain.Config.Tokens;

/// <summary>
///     A token for the tray's own MCP server, made by the user (docs/mcp-tokens/PLAN.md): what an agent that has it may do
///     with other agents, and the subscriptions whose settings the tray writes it into. Its text is not here: it stays
///     with the backend (<see cref="AgentTokenSecrets" />). Compared by value, the subscriptions' order aside.
/// </summary>
/// <param name="Id">Made with the token and never used again, so a deleted token's text cannot come back.</param>
/// <param name="Subscriptions">The ids of this computer's subscriptions; none: the token is only copied by hand.</param>
/// <param name="Skill">Their agents also get the skill that tells when and how to use the server.</param>
public sealed record AgentToken(
    string Id,
    string Name,
    AgentSessions Allowed,
    IReadOnlyList<string> Subscriptions,
    bool Skill = false)
{
    /// <summary>A longer name is cut where it is read, and refused where it is edited.</summary>
    public const int MaxNameLength = 32;

    public bool Equals(AgentToken? other)
    {
        return other is not null && Id == other.Id && Name == other.Name && Allowed == other.Allowed &&
               Skill == other.Skill &&
               Subscriptions.Count == other.Subscriptions.Count &&
               Subscriptions.All(id => other.Subscriptions.Contains(id, StringComparer.Ordinal));
    }

    public static string NewId()
    {
        return Guid.NewGuid().ToString("N");
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Name, Allowed, Subscriptions.Count, Skill);
    }
}
