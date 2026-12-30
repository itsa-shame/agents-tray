using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     A subscription's own launch configuration (<see cref="AgentLaunchConfigs.Subscriptions" />): a configuration's
///     id, or <see cref="AgentLaunchConfigs.NoneChoice" /> for none whatever the agent's default.
/// </summary>
public sealed record LaunchConfigChoice(AgentKind Agent, string AccountId, string ConfigId)
{
    public LaunchConfigChoiceKey Key => new(Agent, AccountId);
}
