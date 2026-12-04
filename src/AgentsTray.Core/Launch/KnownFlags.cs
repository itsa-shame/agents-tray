using System.Text;
using AgentsTray.Core.Sessions.Codex;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>How a flag takes its value: none (a switch), any text, one of fixed choices, or a text that may be left out.</summary>
public enum FlagKind
{
    Switch,
    Value,
    Choice,

    /// <summary><c>--remote-control [name]</c>: alone, or with its value joined as <c>--flag=value</c>.</summary>
    Optional
}

/// <summary>A flag of an agent's CLI the configurations page offers, from the agent's own <c>--help</c>.</summary>
/// <param name="Dangerous">It turns safety checks off: the page marks it.</param>
public sealed record FlagSpec(string Flag, FlagKind Kind, IReadOnlyList<string> Choices, bool Dangerous = false)
{
    /// <summary>The resource with the flag's description: <c>Flag</c> + agent + the flag in Pascal case.</summary>
    public string HelpKey(AgentKind agent)
    {
        return "Flag" + AgentKinds.DisplayName(agent) + KnownFlags.Pascal(Flag);
    }
}

/// <summary>An environment variable of an agent the page offers, from its documentation.</summary>
public sealed record EnvSpec(string Name)
{
    public string HelpKey => "Env" + KnownFlags.Pascal(Name);
}

/// <summary>
///     The flags and environment variables each agent documents for interactive sessions (Claude Code's, Codex's and the
///     Antigravity CLI's <c>--help</c>, Claude Code's environment variable reference), and the ones the tray sets itself
///     or that make no sense for a session it starts (resume, print mode, the working folder, the subscription), which a
///     configuration may not hold.
/// </summary>
public static class KnownFlags
{
    private static readonly string[] Efforts = ["low", "medium", "high", "xhigh", "max"];

    private static readonly IReadOnlyList<FlagSpec> Claude =
    [
        Value("--model"),
        Choice("--permission-mode", "acceptEdits", "auto", "bypassPermissions", "manual", "dontAsk", "plan"),
        Choice("--effort", Efforts),
        Value("--fallback-model"),
        Value("--agent"),
        Value("--add-dir"),
        Value("--allowed-tools"),
        Value("--disallowed-tools"),
        Value("--append-system-prompt"),
        Value("--mcp-config"),
        Switch("--strict-mcp-config"),
        Value("--settings"),
        Optional("--remote-control"),
        Value("--remote-control-session-name-prefix"),
        Value("--name"),
        Optional("--worktree"),
        Switch("--ide"),
        Switch("--chrome"),
        Switch("--verbose"),
        Optional("--debug"),
        Switch("--safe-mode"),
        Switch("--allow-dangerously-skip-permissions", true),
        Switch("--dangerously-skip-permissions", true)
    ];

    private static readonly IReadOnlyList<FlagSpec> Codex =
    [
        Value("--model"),
        Value("--profile"),
        Choice("--sandbox", "read-only", "workspace-write", "danger-full-access"),
        Choice("--ask-for-approval", "on-request", "never"),
        Switch("--approve-for-me"),
        Switch("--search"),
        Value("--add-dir"),
        Value("--config"),
        Value("--enable"),
        Value("--disable"),
        Switch("--oss"),
        Choice("--local-provider", "lmstudio", "ollama"),
        Switch("--no-alt-screen"),
        Switch("--no-daemon"),
        Switch("--dangerously-bypass-approvals-and-sandbox", true)
    ];

    private static readonly IReadOnlyList<FlagSpec> Antigravity =
    [
        Value("--model"),
        Choice("--mode", "accept-edits", "auto", "plan"),
        Choice("--effort", Efforts),
        Value("--agent"),
        Value("--add-dir"),
        Value("--project"),
        Switch("--new-project"),
        Switch("--sandbox"),
        Switch("--remote-control"),
        Value("--settings"),
        Value("--log-file"),
        Switch("--dangerously-skip-permissions", true)
    ];

    private static readonly IReadOnlyList<EnvSpec> ClaudeEnvironment =
    [
        new("ANTHROPIC_MODEL"), new("CLAUDE_CODE_SUBAGENT_MODEL"), new("CLAUDE_CODE_MAX_OUTPUT_TOKENS"),
        new("MAX_THINKING_TOKENS"),
        new("MAX_MCP_OUTPUT_TOKENS"), new("BASH_DEFAULT_TIMEOUT_MS"), new("BASH_MAX_TIMEOUT_MS"), new("MCP_TIMEOUT"),
        new("DISABLE_TELEMETRY"), new("HTTPS_PROXY")
    ];

    /// <summary>Flags the tray handles (resume, the folder) or that end the session at once (print mode, help, version).</summary>
    private static readonly IReadOnlyDictionary<AgentKind, HashSet<string>> ReservedFlags =
        new Dictionary<AgentKind, HashSet<string>>
        {
            [AgentKind.Claude] = new(StringComparer.Ordinal)
            {
                "--resume", "-r", "--continue", "-c", "--print", "-p", "--session-id", "--fork-session", "--bg",
                "--background", "--desktop",
                "--cloud", "--teleport", "--from-pr", "--output-format", "--input-format", "--version", "-v", "--help",
                "-h"
            },
            [AgentKind.Codex] = new(StringComparer.Ordinal)
                { "--cd", "-C", "--remote", "--image", "-i", "--version", "-V", "--help", "-h" },
            [AgentKind.Antigravity] = new(StringComparer.Ordinal)
            {
                "--conversation", "-r", "--resume", "--continue", "-c", "--print", "-p", "--prompt",
                "--prompt-interactive", "-i", "--output-format",
                "--input-format", "--json-schema", "--print-timeout", "--disable-slash-commands",
                AgentCommand.GeminiDirFlag
            }
        };

    /// <summary>Variables the tray sets (the subscription, the update freeze) or that mark an agent's own child processes.</summary>
    private static readonly HashSet<string> ReservedVariables = new(StringComparer.OrdinalIgnoreCase)
    {
        ClaudeCommand.TokenVariable, ClaudeCommand.AccountVariable, CodexSessionScanner.HomeVariable,
        AgentCommand.SshVariable,
        "SSH_CLIENT", "SSH_TTY", "AGY_CLI_DISABLE_AUTO_UPDATE", "DISABLE_AUTOUPDATER", "DISABLE_UPDATES", "PATH",
        "CLAUDECODE", "CLAUDE_PID",
        "CLAUDE_CODE_SESSION_ID", "CLAUDE_CODE_CHILD_SESSION", "CODEX_THREAD_ID", "CODEX_SESSION_ID", "CODEX_SANDBOX"
    };

    public static IReadOnlyList<FlagSpec> For(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => Codex,
            AgentKind.Antigravity => Antigravity,
            _ => Claude
        };
    }

    public static IReadOnlyList<EnvSpec> EnvironmentFor(AgentKind agent)
    {
        return agent == AgentKind.Claude ? ClaudeEnvironment : [];
    }

    public static FlagSpec? Find(AgentKind agent, string flag)
    {
        return For(agent).FirstOrDefault(spec => spec.Flag == flag);
    }

    public static bool IsReservedFlag(AgentKind agent, string flag)
    {
        return ReservedFlags[agent].Contains(flag.Split('=')[0]);
    }

    public static bool IsReservedVariable(string name)
    {
        return ReservedVariables.Contains(name);
    }

    /// <summary><c>--permission-mode</c> → <c>PermissionMode</c>, <c>MAX_THINKING_TOKENS</c> → <c>MaxThinkingTokens</c>.</summary>
    public static string Pascal(string name)
    {
        var builder = new StringBuilder();
        foreach (var part in name.Split(['-', '_'], StringSplitOptions.RemoveEmptyEntries))
            builder.Append(char.ToUpperInvariant(part[0])).Append(part[1..].ToLowerInvariant());

        return builder.ToString();
    }

    private static FlagSpec Switch(string flag, bool dangerous = false)
    {
        return new FlagSpec(flag, FlagKind.Switch, [], dangerous);
    }

    private static FlagSpec Value(string flag)
    {
        return new FlagSpec(flag, FlagKind.Value, []);
    }

    private static FlagSpec Optional(string flag)
    {
        return new FlagSpec(flag, FlagKind.Optional, []);
    }

    private static FlagSpec Choice(string flag, params string[] choices)
    {
        return new FlagSpec(flag, FlagKind.Choice, choices);
    }
}