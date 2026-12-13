using AgentsTray.Domain.Agents;

namespace AgentsTray.WinUI.Resources;

/// <summary>
///     The texts of the Add subscription window (docs/remote-agents/ui.md, Add subscription): its steps, the machine
///     choice, the agent's install, the subscription's forms and the waits. A place ("on this computer", "on build box")
///     is a text of its own, so a sentence reads the same in both languages for either.
/// </summary>
public sealed partial class Texts
{
    // The steps (Add machine's own come from Texts.Machines).
    public string StepMachine => Get();
    public string StepAgent => Get();
    public string StepSubscription => Get();

    // The machine step.
    public string MachineStepHelp => Get();
    public string NewServerOption => Get();
    public string NewServerNote => Get();
    public string AgentThere => Get();
    public string AgentMissing => Get();
    public string ReadingMachine => Get();
    public string OnThisComputer => Get();
    public string OnMachine => Get();
    public string AgentRequiredNote => Get();

    // The agent's install.
    public string InstallAgentIntro => Get();
    public string ReadingInstallMethods => Get();
    public string WaitingForInstall => Get();
    public string InstallMethodsFailed => Get();
    public string InstallNoMethod => Get();

    // The subscription.
    public string TokenOnServerNote => Get();
    public string SignInIntro => Get();
    public string SignInNameHelp => Get();
    public string WaitingForSignIn => Get();
    public string SignedInDone => Get();
    public string WaitingForMachine => Get();

    /// <summary>The window's title and the menus' tooltip for an agent: "Add Codex subscription".</summary>
    public string AddSubscriptionFor(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => AddClaudeSubscription,
            AgentKind.Antigravity => AddAntigravitySubscription,
            _ => AddCodexSubscription
        };
    }
}
