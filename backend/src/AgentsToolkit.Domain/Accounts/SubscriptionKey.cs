namespace AgentsToolkit.Domain.Accounts;

/// <summary>A subscription named across machines: its machine (null = this computer) and its id there.</summary>
public sealed record SubscriptionKey(string? MachineId, string AccountId)
{
    public string Text => SubscriptionKeys.Of(MachineId, AccountId);
}
