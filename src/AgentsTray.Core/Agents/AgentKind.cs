namespace AgentsTray.Core.Agents;

/// <summary>The coding-agent CLIs the tray knows: Claude Code, OpenAI Codex CLI and Google Antigravity CLI.</summary>
public enum AgentKind
{
    Claude,
    Codex,
    Antigravity,
}

public static class AgentKinds
{
    public static readonly IReadOnlyList<AgentKind> All = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    /// <summary>The code used in config.json and on the CLI's command line.</summary>
    public static string Code(AgentKind kind) => kind switch
    {
        AgentKind.Codex => "codex",
        AgentKind.Antigravity => "antigravity",
        _ => "claude",
    };

    public static AgentKind? Parse(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "claude" => AgentKind.Claude,
        "codex" => AgentKind.Codex,
        "antigravity" or "agy" => AgentKind.Antigravity,
        _ => null,
    };

    /// <summary>The product name the card shows; not translated.</summary>
    public static string DisplayName(AgentKind kind) => kind switch
    {
        AgentKind.Codex => "Codex",
        AgentKind.Antigravity => "Antigravity",
        _ => "Claude",
    };

    /// <summary>The id of the single login row of an agent without subscriptions of its own (Codex, Antigravity).</summary>
    public static string LoginId(AgentKind kind) => Code(kind);
}
