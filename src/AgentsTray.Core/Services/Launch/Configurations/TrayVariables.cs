using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Sessions.Codex;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Launch.Configurations;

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