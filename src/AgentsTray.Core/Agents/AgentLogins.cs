using AgentsTray.Core.Paths;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Agents;

/// <summary>
///     Whether an agent's CLI is signed in, told from its files alone (no token is read): until it is, "+"
///     offers to sign in and the settings say "Not signed in" (the main tile shows anyway while the agent is
///     installed). Claude always counts: its main subscription is the one Claude Code itself is signed in with.
/// </summary>
public static class AgentLogins
{
    public static bool IsSignedIn(AgentKind agent, CodexPaths codex, AntigravityPaths antigravity)
    {
        return agent switch
        {
            AgentKind.Codex => File.Exists(codex.AuthFile),
            AgentKind.Antigravity =>
                antigravity.SignedInTraces.Any(path => File.Exists(path) || Directory.Exists(path)),
            _ => true
        };
    }
}