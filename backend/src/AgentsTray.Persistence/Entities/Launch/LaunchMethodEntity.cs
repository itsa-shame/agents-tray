using AgentsTray.Domain;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.Persistence.Entities.Launch;

/// <summary>
///     launch_methods: a subscription's own launch method instead of the default (an app's code). No foreign key to
///     accounts: a choice outlives its subscription, as the launch configurations' choices do.
/// </summary>
internal sealed class LaunchMethodEntity
{
    public required string Agent { get; set; }

    public required string AccountId { get; set; }

    public required string AppId { get; set; }

    /// <summary>The choice; null for an unknown agent, a bad subscription id or an app code that is not one.</summary>
    public LaunchMethodChoice? ToLaunchMethodChoice()
    {
        return AgentKinds.Parse(Agent) is { } agent && Ids.IsAccountId(AccountId) && LaunchAppIds.IsId(AppId)
            ? new LaunchMethodChoice(agent, AccountId, AppId)
            : null;
    }

    public static LaunchMethodEntity From(LaunchMethodChoice choice)
    {
        return new LaunchMethodEntity
            { Agent = AgentKinds.Code(choice.Agent), AccountId = choice.AccountId, AppId = choice.AppId };
    }
}
