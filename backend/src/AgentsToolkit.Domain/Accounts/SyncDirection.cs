namespace AgentsToolkit.Domain.Accounts;

/// <summary>Which way a sync with the agent's master copies: Settings › Subscriptions' Take from / Give to master.</summary>
public enum SyncDirection
{
    /// <summary>The master's items into the chosen subscription's folder.</summary>
    FromMaster,

    /// <summary>The chosen subscription's items into the master's folder.</summary>
    ToMaster
}
