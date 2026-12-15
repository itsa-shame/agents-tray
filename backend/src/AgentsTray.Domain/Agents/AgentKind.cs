namespace AgentsTray.Domain.Agents;

/// <summary>The coding-agent CLIs the tray knows: Claude Code, OpenAI Codex CLI and Google Antigravity CLI.</summary>
public enum AgentKind
{
    Claude,
    Codex,
    Antigravity
}

public static class AgentKinds
{
    public static readonly IReadOnlyList<AgentKind> All = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    /// <summary>The code stored in the settings and used on the CLI's command line.</summary>
    public static string Code(AgentKind kind)
    {
        return kind switch
        {
            AgentKind.Codex => "codex",
            AgentKind.Antigravity => "antigravity",
            _ => "claude"
        };
    }

    public static AgentKind? Parse(string? code)
    {
        return code?.Trim().ToLowerInvariant() switch
        {
            "claude" => AgentKind.Claude,
            "codex" => AgentKind.Codex,
            "antigravity" or "agy" => AgentKind.Antigravity,
            _ => null
        };
    }

    /// <summary>The product name the card shows; not translated.</summary>
    public static string DisplayName(AgentKind kind)
    {
        return kind switch
        {
            AgentKind.Codex => "Codex",
            AgentKind.Antigravity => "Antigravity",
            _ => "Claude"
        };
    }

    /// <summary>The command name, as the user would type it.</summary>
    public static string CommandName(AgentKind kind)
    {
        return kind switch
        {
            AgentKind.Codex => "codex",
            AgentKind.Antigravity => "agy",
            _ => "claude"
        };
    }

    /// <summary>
    ///     The id of an agent's own login: the main Codex and Antigravity accounts (
    ///     <see cref="Accounts.AccountsState.MainIdOf" />).
    /// </summary>
    public static string LoginId(AgentKind kind)
    {
        return Code(kind);
    }

    /// <summary>Whether the agent can run on more than one subscription: every agent the tray knows.</summary>
    public static bool HasSubscriptions(AgentKind kind)
    {
        return kind is AgentKind.Claude or AgentKind.Codex or AgentKind.Antigravity;
    }

    /// <summary>
    ///     Whether a subscription besides the main one can live in a folder of its own: every agent's can (Claude's in a
    ///     CLAUDE_CONFIG_DIR, besides its setup tokens: <see cref="HasTokens" />).
    /// </summary>
    public static bool HasFolders(AgentKind kind)
    {
        return kind is AgentKind.Claude or AgentKind.Codex or AgentKind.Antigravity;
    }

    /// <summary>Whether a subscription besides the main one can be a long-lived token instead of a folder (Claude).</summary>
    public static bool HasTokens(AgentKind kind)
    {
        return kind == AgentKind.Claude;
    }

    /// <summary>
    ///     The agent "New agent" starts without a tile: the chosen default while it is installed, else the first installed
    ///     agent; with nothing installed the chosen one (the launch then says it is not found).
    /// </summary>
    public static AgentKind LaunchDefault(AgentKind chosen, IReadOnlyList<AgentKind> installed)
    {
        return installed.Count == 0 || installed.Contains(chosen) ? chosen : installed[0];
    }
}