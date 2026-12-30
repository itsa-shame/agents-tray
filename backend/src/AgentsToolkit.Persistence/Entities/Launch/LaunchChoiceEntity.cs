using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_choices: a subscription's own launch configuration instead of the agent's default: a configuration's id,
///     or <c>""</c> for none. No foreign key to accounts: a choice outlives its subscription, as it did in config.json.
/// </summary>
internal sealed class LaunchChoiceEntity
{
    public required string Agent { get; set; }

    public required string AccountId { get; set; }

    public required string ConfigId { get; set; }

    /// <summary>
    ///     The choice; null for an unknown agent, a bad subscription id or a configuration id that is neither an id nor
    ///     <see cref="AgentLaunchConfigs.NoneChoice" />.
    /// </summary>
    public LaunchConfigChoice? ToLaunchConfigChoice()
    {
        return AgentKinds.Parse(Agent) is { } agent && Ids.IsAccountId(AccountId) &&
               (ConfigId == AgentLaunchConfigs.NoneChoice || LaunchConfigs.IsId(ConfigId))
            ? new LaunchConfigChoice(agent, AccountId, ConfigId)
            : null;
    }

    public static LaunchChoiceEntity From(LaunchConfigChoice choice)
    {
        return new LaunchChoiceEntity
            { Agent = AgentKinds.Code(choice.Agent), AccountId = choice.AccountId, ConfigId = choice.ConfigId };
    }
}
