using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>One subscription's own launch method: agent and subscription key (<see cref="SubscriptionKeys" />).</summary>
public sealed record LaunchMethodKey(AgentKind Agent, string AccountId);

/// <summary>
///     A subscription's own launch method instead of the default (table launch_methods). <see cref="AccountId" /> is the
///     subscription's key: its id on this computer, <c>&lt;machineId&gt;/&lt;id&gt;</c> for a server's, whose terminal is the
///     local user's choice too.
/// </summary>
public sealed record LaunchMethodChoice(AgentKind Agent, string AccountId, string AppId)
{
    public LaunchMethodKey Key => new(Agent, AccountId);
}

/// <summary>
///     Where agents start (Settings › Launch › Method): the default method (null = the system's terminal,
///     <see cref="LaunchAppsSnapshot.SystemId" />) and each subscription's own by its key (one not listed follows the
///     default).
///     Codes only: whether the app is there is the scan's business. Immutable, compared by value.
/// </summary>
public sealed record LaunchMethods(string? DefaultId)
{
    /// <summary>More subscription choices than this are ignored.</summary>
    public const int MaxChoices = 120;

    public static readonly LaunchMethods None = new((string?)null);

    public IReadOnlyDictionary<LaunchMethodKey, string> Subscriptions { get; init; } =
        new Dictionary<LaunchMethodKey, string>();

    /// <summary>The subscriptions' choices in a stable order (agent, then id): what the store keeps.</summary>
    public IEnumerable<LaunchMethodChoice> Choices =>
        Subscriptions.OrderBy(entry => entry.Key.Agent)
            .ThenBy(entry => entry.Key.AccountId, StringComparer.Ordinal)
            .Select(entry => new LaunchMethodChoice(entry.Key.Agent, entry.Key.AccountId, entry.Value));

    public bool Equals(LaunchMethods? other)
    {
        return other is not null && DefaultId == other.DefaultId && Subscriptions.Count == other.Subscriptions.Count
               && Subscriptions.All(entry =>
                   other.Subscriptions.TryGetValue(entry.Key, out var value) && value == entry.Value);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(DefaultId, Subscriptions.Count);
    }

    /// <summary>The subscription's own method, or null when it follows the default.</summary>
    public string? ChoiceOf(AgentKind agent, string accountId)
    {
        return Subscriptions.GetValueOrDefault(new LaunchMethodKey(agent, accountId));
    }

    /// <summary>The method a launch on the subscription uses: its own, else the default; null = the system's terminal.</summary>
    public string? ForSubscription(AgentKind agent, string accountId)
    {
        return ChoiceOf(agent, accountId) ?? DefaultId;
    }

    /// <summary>The default set; null (or a code that is not one) = the system's terminal.</summary>
    public LaunchMethods WithDefault(string? appId)
    {
        return this with { DefaultId = LaunchAppIds.IsId(appId) ? appId : null };
    }

    /// <summary>The subscription's own method set, or cleared with null (or a code that is not one) so it follows the default.</summary>
    public LaunchMethods WithSubscription(AgentKind agent, string accountId, string? appId)
    {
        var key = new LaunchMethodKey(agent, accountId);
        var subscriptions = Subscriptions.Where(entry => entry.Key != key)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        if (LaunchAppIds.IsId(appId) && SubscriptionKeys.IsKey(accountId)) subscriptions[key] = appId!;

        return this with { Subscriptions = subscriptions };
    }

    /// <summary>Without the choices of <paramref name="machineId" />'s subscriptions (a server forgotten here).</summary>
    public LaunchMethods WithoutMachine(string machineId)
    {
        return this with
        {
            Subscriptions = Subscriptions.Where(entry => !SubscriptionKeys.IsOn(entry.Key.AccountId, machineId))
                .ToDictionary(entry => entry.Key, entry => entry.Value)
        };
    }

    /// <summary>The choices read back from the store, in their order: a bad one is dropped, past <see cref="MaxChoices" /> ignored.</summary>
    public static LaunchMethods Of(string? defaultId, IEnumerable<LaunchMethodChoice> choices)
    {
        return choices.Take(MaxChoices)
            .Aggregate(None.WithDefault(defaultId),
                (methods, choice) => methods.WithSubscription(choice.Agent, choice.AccountId, choice.AppId));
    }
}
