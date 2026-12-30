using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>
///     What an agent may name in a call: the subscriptions of this computer and of its connected servers with their
///     launch configurations, by id or by name (a server's subscription goes by its key, <c>&lt;server&gt;/&lt;id&gt;</c>). On a
///     server: that server's. A name nobody has is refused with the ones there are, so the model can correct itself.
/// </summary>
/// <param name="ConfigsOf">A machine's launch configurations; null = this machine.</param>
/// <param name="ServerName">A server's name as the user gave it.</param>
internal sealed record Targets(
    AccountsState Accounts,
    Func<string?, LaunchConfigs> ConfigsOf,
    Func<string, string> ServerName)
{
    public static Targets Of(IBackendState state)
    {
        return new Targets(state.Accounts,
            machine => MachineIds.IsLocal(machine)
                ? state.Config.LaunchConfigs
                : state.Servers.FirstOrDefault(server => server.MachineId == machine)?.LaunchConfigs ?? LaunchConfigs.None,
            machine => state.Config.Machines.Find(machine)?.Name ?? machine);
    }

    /// <summary>A server's own: it is its own machine and knows no other.</summary>
    public static Targets Of(MachineState state)
    {
        return new Targets(new AccountsState(state.Accounts, AccountsState.MainId), _ => state.LaunchConfigs, machine => machine);
    }

    public IReadOnlyList<Account> SubscriptionsOf(AgentKind agent)
    {
        return Accounts.Of(agent).ToList();
    }

    /// <summary>The agent's default subscription; its main one here when the default is a server's.</summary>
    public Account DefaultOf(AgentKind agent)
    {
        var account = Accounts.DefaultFor(agent);
        return account.IsLocal ? account : Accounts.MainOf(agent);
    }

    /// <exception cref="McpToolException">No subscription of that id or name, or several of that name.</exception>
    public Account Subscription(AgentKind agent, string? named)
    {
        if (named is null) return DefaultOf(agent);

        var all = SubscriptionsOf(agent);
        if (all.FirstOrDefault(account => account.Key == named) is { } exact) return exact;

        // This computer's wins over a server's of the same name: nothing goes to a server unless it is meant.
        var same = all.Where(account => Same(account.Name, named)).ToList();
        if (same.FirstOrDefault(account => account.IsLocal) is { } local) return local;

        return same.Count switch
        {
            1 => same[0],
            0 => throw Unknown("subscription", agent, named, all.Select(account => account.Key)),
            _ => throw new McpToolException(
                $"Several servers have a subscription \"{named}\". Name one of: {string.Join(", ", same.Select(account => account.Key))}.")
        };
    }

    /// <summary>Null when none is named: the launch then takes the subscription's own.</summary>
    /// <exception cref="McpToolException">No configuration of that id or name.</exception>
    public LaunchConfig? Configuration(AgentKind agent, string? machine, string? named)
    {
        if (named is null) return null;

        var configs = ConfigsOf(machine).For(agent);
        return configs.Find(named) ?? configs.Items.FirstOrDefault(config => Same(config.Name, named)) ??
               throw Unknown("launch configuration", agent, named, configs.Items.Select(config => config.Id));
    }

    private static bool Same(string name, string named)
    {
        return string.Equals(name, named, StringComparison.OrdinalIgnoreCase);
    }

    private static McpToolException Unknown(string what, AgentKind agent, string named, IEnumerable<string> ids)
    {
        var known = string.Join(", ", ids);
        return new McpToolException(
            $"{AgentKinds.DisplayName(agent)} has no {what} \"{named}\". There are: {(known.Length == 0 ? "none" : known)}.");
    }
}
