namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>A variable the tray itself sets in an agent's process, and when.</summary>
public enum TrayVariableWhen
{
    /// <summary>For a subscription besides the agent's main one.</summary>
    OtherSubscription,

    /// <summary>For every launch from the tray.</summary>
    Always,

    /// <summary>While the agent's updates are frozen (Installations).</summary>
    Frozen,

    /// <summary>For a subscription with a browser profile (Settings › Subscriptions).</summary>
    BrowserProfile
}