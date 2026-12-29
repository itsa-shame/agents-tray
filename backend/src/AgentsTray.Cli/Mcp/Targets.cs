using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;

namespace AgentsTray.Cli.Mcp;

/// <summary>
///     What an agent may name in a call: this computer's subscriptions and launch configurations, by id or by name. A
///     name nobody has is refused with the ones there are, so the model can correct itself.
/// </summary>
internal static class Targets
{
    public static IReadOnlyList<Account> SubscriptionsOf(IBackendState state, AgentKind agent)
    {
        return state.Accounts.Of(agent).Where(account => account.IsLocal).ToList();
    }

    /// <summary>The agent's default subscription; its main one when the default is a server's.</summary>
    public static Account DefaultOf(IBackendState state, AgentKind agent)
    {
        var account = state.Accounts.DefaultFor(agent);
        return account.IsLocal ? account : state.Accounts.MainOf(agent);
    }

    /// <exception cref="McpToolException">No subscription of that id or name.</exception>
    public static Account Subscription(IBackendState state, AgentKind agent, string? named)
    {
        if (named is null) return DefaultOf(state, agent);

        var all = SubscriptionsOf(state, agent);
        return all.FirstOrDefault(account => account.Id == named) ??
               all.FirstOrDefault(account => Same(account.Name, named)) ??
               throw Unknown("subscription", agent, named, all.Select(account => account.Id));
    }

    /// <summary>Null when none is named: the launch then takes the subscription's own.</summary>
    /// <exception cref="McpToolException">No configuration of that id or name.</exception>
    public static LaunchConfig? Configuration(IBackendState state, AgentKind agent, string? named)
    {
        if (named is null) return null;

        var configs = state.Config.LaunchConfigs.For(agent);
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
