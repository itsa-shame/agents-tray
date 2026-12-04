using AgentsTray.Core.Sessions.Codex;
using AgentsTray.Core.Versions;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>A variable the tray itself sets in an agent's process, and when.</summary>
public enum TrayVariableWhen
{
    /// <summary>For a subscription besides the agent's main one.</summary>
    OtherSubscription,

    /// <summary>For every launch from the tray.</summary>
    Always,

    /// <summary>While the agent's updates are frozen (Installations).</summary>
    Frozen
}

/// <summary>A variable the tray sets for the session: its name, the value as the page shows it (a secret is hidden), when.</summary>
public sealed record TrayVariable(string Name, string Value, TrayVariableWhen When, bool IsSecret = false)
{
    public string HelpKey => "TrayVariable" + KnownFlags.Pascal(Name);
}

/// <summary>
///     The variables the tray sets in an agent's process itself, which a configuration may not set: the subscription's
///     token
///     and id (Claude), its Codex folder, and for the Antigravity CLI the SSH marker that keeps a subscription's sign-in
///     in a
///     file of its folder and the update freeze. They exist only in that session's process: nothing saves them, and they
///     are gone when the session ends.
/// </summary>
public static class TrayVariables
{
    public static IReadOnlyList<TrayVariable> For(AgentKind agent, string codexHomeExample)
    {
        return agent switch
        {
            AgentKind.Codex =>
            [
                new TrayVariable(CodexSessionScanner.HomeVariable, codexHomeExample,
                    TrayVariableWhen.OtherSubscription)
            ],
            AgentKind.Antigravity =>
            [
                new TrayVariable(AgentCommand.SshVariable, AgentCommand.SshValue, TrayVariableWhen.OtherSubscription),
                new TrayVariable(UpdateFreeze.AgyVariable, "true", TrayVariableWhen.Frozen)
            ],
            _ =>
            [
                new TrayVariable(ClaudeCommand.TokenVariable, "••••••••", TrayVariableWhen.OtherSubscription, true),
                new TrayVariable(ClaudeCommand.AccountVariable, "<subscription>", TrayVariableWhen.Always)
            ]
        };
    }
}