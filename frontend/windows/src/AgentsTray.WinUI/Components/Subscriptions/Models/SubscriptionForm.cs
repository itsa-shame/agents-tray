namespace AgentsTray.WinUI.Components.Subscriptions.Models;

/// <summary>What the Subscription step shows for the agent on the chosen machine.</summary>
public enum SubscriptionForm
{
    /// <summary>The machine is not ready yet (a server connecting, its scan not read): a wait.</summary>
    Waiting,

    /// <summary>Claude: a name and a setup token.</summary>
    Token,

    /// <summary>Codex or Antigravity signed in there: another subscription with a folder of its own.</summary>
    Folder,

    /// <summary>Codex or Antigravity not signed in there: the main subscription's sign-in in a terminal.</summary>
    SignIn
}
