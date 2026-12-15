using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Launch.Configurations;

/// <summary>
///     The variables the tray sets in an agent's process itself, which a configuration may not set: the subscription's
///     token or folder and its id (Claude), its Codex folder, and for the Antigravity CLI the SSH marker that keeps a
///     subscription's sign-in in a file of its folder and the update freeze. They exist only in that session's process: nothing saves them, and they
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
                new TrayVariable(AgentLaunchNames.CodexHomeVariable, codexHomeExample,
                    TrayVariableWhen.OtherSubscription)
            ],
            AgentKind.Antigravity =>
            [
                new TrayVariable(AgentLaunchNames.SshVariable, AgentLaunchNames.SshValue, TrayVariableWhen.OtherSubscription),
                new TrayVariable(AgentLaunchNames.AgyAutoUpdateVariable, "true", TrayVariableWhen.Frozen)
            ],
            _ =>
            [
                new TrayVariable(AgentLaunchNames.ClaudeTokenVariable, "••••••••", TrayVariableWhen.OtherSubscription, true),
                new TrayVariable(AgentLaunchNames.ClaudeConfigDirVariable, "<subscription folder>",
                    TrayVariableWhen.OtherSubscription),
                new TrayVariable(AgentLaunchNames.TrayAccountVariable, "<subscription>", TrayVariableWhen.Always)
            ]
        };
    }
}