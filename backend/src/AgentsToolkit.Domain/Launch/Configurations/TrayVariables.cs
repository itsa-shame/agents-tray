using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>
///     The variables the tray sets in an agent's process itself, which a configuration may not set: the subscription's
///     folder, its id and Claude in Chrome for one with a browser profile (Claude), its Codex folder, and for the Antigravity CLI the SSH marker that keeps a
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
                new TrayVariable(AgentLaunchNames.ClaudeConfigDirVariable, "<subscription folder>",
                    TrayVariableWhen.OtherSubscription),
                new TrayVariable(AgentLaunchNames.ClaudeChromeVariable, "1", TrayVariableWhen.BrowserProfile),
                new TrayVariable(AgentLaunchNames.TrayAccountVariable, "<subscription>", TrayVariableWhen.Always)
            ]
        };
    }
}