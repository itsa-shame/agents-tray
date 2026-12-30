using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>A flag of an agent's CLI the configurations page offers, from the agent's own <c>--help</c>.</summary>
/// <param name="Dangerous">It turns safety checks off: the page marks it.</param>
public sealed record FlagSpec(string Flag, FlagKind Kind, IReadOnlyList<string> Choices, bool Dangerous = false)
{
    /// <summary>The resource with the flag's description: <c>Flag</c> + agent + the flag in Pascal case.</summary>
    public string HelpKey(AgentKind agent)
    {
        return "Flag" + AgentKinds.DisplayName(agent) + KnownFlags.Pascal(Flag);
    }
}