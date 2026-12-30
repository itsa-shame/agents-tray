namespace AgentsToolkit.Domain.Accounts;

/// <summary>A subscription and the folder its login, sessions and settings live in.</summary>
public sealed record SubscriptionFolder(string AccountId, string Path);