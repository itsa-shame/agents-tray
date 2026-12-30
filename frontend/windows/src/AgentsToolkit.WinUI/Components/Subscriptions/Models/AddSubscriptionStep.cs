namespace AgentsToolkit.WinUI.Components.Subscriptions.Models;

/// <summary>
///     The Add subscription window's steps, in order (docs/remote-agents/ui.md, Add subscription). A path shows some of
///     them: the machine, then the agent's install where it is missing, or Add machine's five steps for a new server, then
///     the subscription.
/// </summary>
public enum AddSubscriptionStep
{
    /// <summary>This computer, a stored server, or a new server.</summary>
    Machine,

    /// <summary>The agent is missing on the chosen machine: how to install it, the install's terminal, the wait.</summary>
    Agent,

    /// <summary>Add machine's steps for a new server (AddMachineStep), drawn by its own view.</summary>
    Server,

    HostKey,

    Access,

    Check,

    Install,

    /// <summary>The subscription on the machine: Claude's token, another folder, or the main subscription's sign-in.</summary>
    Subscription
}
