using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Domain.Config;

/// <summary>
///     A subscription tile's look by the subscription (its machine, null = this computer, and its id): one entry of
///     <see cref="TileLooks" />, which keys it by <see cref="Key" />.
/// </summary>
public sealed record AccountTileLook(string AccountId, TileLook Look)
{
    public string? MachineId { get; init; }

    public string Key => SubscriptionKeys.Of(MachineId, AccountId);

    /// <summary>The entry of a key (<see cref="SubscriptionKeys" />); null when it is not one.</summary>
    public static AccountTileLook? Of(string key, TileLook look)
    {
        return SubscriptionKeys.Split(key) is { } split
            ? new AccountTileLook(split.AccountId, look) { MachineId = split.MachineId }
            : null;
    }
}
