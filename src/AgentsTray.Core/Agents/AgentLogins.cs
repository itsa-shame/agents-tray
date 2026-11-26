using AgentsTray.Core.Paths;

namespace AgentsTray.Core.Agents;

/// <summary>
/// Whether an agent's CLI is signed in, told from its files alone (no token is read): a Codex or
/// Antigravity tile exists once it is, and "+" offers to sign in until then. Claude always counts:
/// its main subscription is the one Claude Code itself is signed in with.
/// </summary>
public static class AgentLogins
{
    public static bool IsSignedIn(AgentKind agent, CodexPaths codex, AntigravityPaths antigravity) => agent switch
    {
        AgentKind.Codex => File.Exists(codex.AuthFile),
        AgentKind.Antigravity => antigravity.SignedInTraces.Any(path => File.Exists(path) || Directory.Exists(path)),
        _ => true,
    };
}
