using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_methods: a subscription's own launch method instead of the default (an app's code), by agent, machine and
///     subscription (a server's subscription opens in the local terminal the user chose). No foreign key to accounts: a
///     choice outlives its subscription, as the launch configurations' choices do.
/// </summary>
internal sealed class LaunchMethodEntity
{
    public required string Agent { get; set; }

    public string MachineId { get; set; } = Domain.Config.Machines.MachineIds.Local;

    public required string AccountId { get; set; }

    public required string AppId { get; set; }

    /// <summary>
    ///     The choice, its subscription by key; null for an unknown agent, a bad machine or subscription id or an app code
    ///     that is not one.
    /// </summary>
    public LaunchMethodChoice? ToLaunchMethodChoice()
    {
        return AgentKinds.Parse(Agent) is { } agent && Ids.IsAccountId(AccountId) && LaunchAppIds.IsId(AppId) &&
               MachineColumn.TryRead(MachineId, out var machine)
            ? new LaunchMethodChoice(agent, SubscriptionKeys.Of(machine, AccountId), AppId)
            : null;
    }

    /// <exception cref="ArgumentException">The choice's subscription is not a key.</exception>
    public static LaunchMethodEntity From(LaunchMethodChoice choice)
    {
        var key = SubscriptionKeys.Split(choice.AccountId)
                  ?? throw new ArgumentException($"Not a subscription key: {choice.AccountId}", nameof(choice));
        return new LaunchMethodEntity
        {
            Agent = AgentKinds.Code(choice.Agent), MachineId = MachineColumn.Of(key.MachineId),
            AccountId = key.AccountId, AppId = choice.AppId
        };
    }
}
