using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>The agent process the CLI launcher starts inside the terminal.</summary>
public static class AgentCommand
{
    /// <param name="executable">The agent's executable (a native binary, or an npm .cmd shim on Windows).</param>
    /// <param name="accountId">The subscription; only Claude has more than one.</param>
    /// <param name="token">The subscription's token (Claude, non-main subscriptions only).</param>
    /// <param name="resumeSessionId">The session (Codex thread, Antigravity conversation) to resume.</param>
    /// <param name="signIn">Sign in instead: <c>codex login</c>; Antigravity has no such command and asks on start.</param>
    public static ProcessStartSpec For(AgentKind kind, string executable, string folder, string accountId, string? token, string? resumeSessionId,
        bool signIn = false)
    {
        if (resumeSessionId is not null && !Ids.IsSessionId(resumeSessionId))
        {
            throw new ArgumentException("The session id is not valid.", nameof(resumeSessionId));
        }

        // The ids are checked above, so nothing here needs quoting even when an npm .cmd shim re-parses the line.
        string[] arguments = (kind, resumeSessionId) switch
        {
            (AgentKind.Codex, null) when signIn => ["login"],
            (AgentKind.Claude, _) => [],
            (_, null) => [],
            (AgentKind.Codex, _) => ["resume", resumeSessionId],
            _ => ["--conversation", resumeSessionId],
        };
        return kind == AgentKind.Claude
            ? ClaudeCommand.For(executable, folder, accountId, token, resumeSessionId)
            : new ProcessStartSpec(executable, arguments, ProcessStartSpec.NoEnvironment, folder);
    }
}
