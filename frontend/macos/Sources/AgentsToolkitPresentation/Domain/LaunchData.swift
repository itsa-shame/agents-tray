// What Domain knows of the agents' command lines (backend/src/AgentsToolkit.Domain/Launch/Configurations/KnownFlags.cs)
// and the launch presets (Launch/LaunchPresets.cs); kept in step with them by hand.

import AgentsToolkitProtocol

/// The agents' documented flags and variables, the reserved ones, and the launch presets.
public enum LaunchData {
    public static func flags(_ agent: AgentKind) -> [FlagSpec] {
        switch agent {
        case .claude:
            return [
                FlagSpec(flag: "--model", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--permission-mode", kind: .choice, choices: ["acceptEdits", "auto", "bypassPermissions", "manual", "dontAsk", "plan"], dangerous: false),
                FlagSpec(flag: "--effort", kind: .choice, choices: ["low", "medium", "high", "xhigh", "max"], dangerous: false),
                FlagSpec(flag: "--fallback-model", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--agent", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--add-dir", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--allowed-tools", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--disallowed-tools", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--append-system-prompt", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--mcp-config", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--strict-mcp-config", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--settings", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--remote-control", kind: .optional, choices: [], dangerous: false),
                FlagSpec(flag: "--remote-control-session-name-prefix", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--name", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--worktree", kind: .optional, choices: [], dangerous: false),
                FlagSpec(flag: "--ide", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--chrome", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--verbose", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--debug", kind: .optional, choices: [], dangerous: false),
                FlagSpec(flag: "--safe-mode", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--allow-dangerously-skip-permissions", kind: .switch, choices: [], dangerous: true),
                FlagSpec(flag: "--dangerously-skip-permissions", kind: .switch, choices: [], dangerous: true),
            ]
        case .codex:
            return [
                FlagSpec(flag: "--model", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--profile", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--sandbox", kind: .choice, choices: ["read-only", "workspace-write", "danger-full-access"], dangerous: false),
                FlagSpec(flag: "--ask-for-approval", kind: .choice, choices: ["on-request", "never"], dangerous: false),
                FlagSpec(flag: "--approve-for-me", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--search", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--add-dir", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--config", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--enable", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--disable", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--oss", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--local-provider", kind: .choice, choices: ["lmstudio", "ollama"], dangerous: false),
                FlagSpec(flag: "--no-alt-screen", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--no-daemon", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--dangerously-bypass-approvals-and-sandbox", kind: .switch, choices: [], dangerous: true),
            ]
        case .antigravity:
            return [
                FlagSpec(flag: "--model", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--mode", kind: .choice, choices: ["accept-edits", "auto", "plan"], dangerous: false),
                FlagSpec(flag: "--effort", kind: .choice, choices: ["low", "medium", "high", "xhigh", "max"], dangerous: false),
                FlagSpec(flag: "--agent", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--add-dir", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--project", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--new-project", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--sandbox", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--remote-control", kind: .switch, choices: [], dangerous: false),
                FlagSpec(flag: "--settings", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--log-file", kind: .value, choices: [], dangerous: false),
                FlagSpec(flag: "--dangerously-skip-permissions", kind: .switch, choices: [], dangerous: true),
            ]
        }
    }

    public static func environment(_ agent: AgentKind) -> [String] {
        switch agent {
        case .claude: return ["ANTHROPIC_MODEL", "CLAUDE_CODE_SUBAGENT_MODEL", "CLAUDE_CODE_MAX_OUTPUT_TOKENS", "MAX_THINKING_TOKENS", "MAX_MCP_OUTPUT_TOKENS", "BASH_DEFAULT_TIMEOUT_MS", "BASH_MAX_TIMEOUT_MS", "MCP_TIMEOUT", "DISABLE_TELEMETRY", "HTTPS_PROXY"]
        case .codex: return []
        case .antigravity: return []
        }
    }

    /// Flags a configuration may not hold (the tray sets them, or they make no sense for a session it starts).
    public static func reservedFlags(_ agent: AgentKind) -> Set<String> {
        switch agent {
        case .claude: return ["--background", "--bg", "--cloud", "--continue", "--desktop", "--fork-session", "--from-pr", "--help", "--input-format", "--output-format", "--print", "--resume", "--session-id", "--teleport", "--version", "-c", "-h", "-p", "-r", "-v"]
        case .codex: return ["--cd", "--help", "--image", "--remote", "--version", "-C", "-V", "-h", "-i"]
        case .antigravity: return ["--continue", "--conversation", "--disable-slash-commands", "--gemini_dir", "--input-format", "--json-schema", "--output-format", "--print", "--print-timeout", "--prompt", "--prompt-interactive", "--resume", "-c", "-i", "-p", "-r"]
        }
    }

    /// Variables a configuration may not set (compared without case).
    public static let reservedVariables: Set<String> = ["AGENTS_TOOLKIT_ACCOUNT", "AGY_CLI_DISABLE_AUTO_UPDATE", "CLAUDECODE", "CLAUDE_CODE_CHILD_SESSION", "CLAUDE_CODE_ENABLE_CFC", "CLAUDE_CODE_OAUTH_TOKEN", "CLAUDE_CODE_SESSION_ID", "CLAUDE_CONFIG_DIR", "CLAUDE_PID", "CODEX_HOME", "CODEX_SANDBOX", "CODEX_SESSION_ID", "CODEX_THREAD_ID", "DISABLE_AUTOUPDATER", "DISABLE_UPDATES", "PATH", "SSH_CLIENT", "SSH_CONNECTION", "SSH_TTY"]

    /// The ready-made configurations each agent starts with (none of them the default).
    public static func presets(_ agent: AgentKind) -> [LaunchConfig] {
        switch agent {
        case .claude:
            return [
                LaunchConfig(id: "plan", name: "Plan", arguments: [LaunchArgument(flag: "--permission-mode", value: "plan")], environment: []),
                LaunchConfig(id: "accept-edits", name: "Accept edits", arguments: [LaunchArgument(flag: "--permission-mode", value: "acceptEdits")], environment: []),
                LaunchConfig(id: "auto", name: "Auto", arguments: [LaunchArgument(flag: "--permission-mode", value: "auto")], environment: []),
                LaunchConfig(id: "remote-control", name: "Remote Control", arguments: [LaunchArgument(flag: "--remote-control", value: nil)], environment: []),
                LaunchConfig(id: "opus-max", name: "Opus, max effort", arguments: [LaunchArgument(flag: "--model", value: "opus"), LaunchArgument(flag: "--effort", value: "max")], environment: []),
                LaunchConfig(id: "worktree", name: "Worktree", arguments: [LaunchArgument(flag: "--worktree", value: nil)], environment: []),
                LaunchConfig(id: "safe-mode", name: "Safe mode", arguments: [LaunchArgument(flag: "--safe-mode", value: nil)], environment: []),
                LaunchConfig(id: "debug", name: "Debug", arguments: [LaunchArgument(flag: "--verbose", value: nil), LaunchArgument(flag: "--debug", value: nil)], environment: []),
                LaunchConfig(id: "skip-permissions", name: "Skip permissions (sandbox)", arguments: [LaunchArgument(flag: "--dangerously-skip-permissions", value: nil)], environment: []),
            ]
        case .codex:
            return [
                LaunchConfig(id: "read-only", name: "Read-only", arguments: [LaunchArgument(flag: "--sandbox", value: "read-only"), LaunchArgument(flag: "--ask-for-approval", value: "on-request")], environment: []),
                LaunchConfig(id: "workspace-write", name: "Workspace write", arguments: [LaunchArgument(flag: "--sandbox", value: "workspace-write"), LaunchArgument(flag: "--ask-for-approval", value: "on-request")], environment: []),
                LaunchConfig(id: "auto-review", name: "Auto review", arguments: [LaunchArgument(flag: "--sandbox", value: "workspace-write"), LaunchArgument(flag: "--approve-for-me", value: nil)], environment: []),
                LaunchConfig(id: "web-search", name: "Web search", arguments: [LaunchArgument(flag: "--search", value: nil)], environment: []),
                LaunchConfig(id: "keep-scrollback", name: "Keep scrollback", arguments: [LaunchArgument(flag: "--no-alt-screen", value: nil)], environment: []),
                LaunchConfig(id: "full-access", name: "Full access (sandboxed machine)", arguments: [LaunchArgument(flag: "--dangerously-bypass-approvals-and-sandbox", value: nil)], environment: []),
            ]
        case .antigravity:
            return [
                LaunchConfig(id: "plan", name: "Plan", arguments: [LaunchArgument(flag: "--mode", value: "plan")], environment: []),
                LaunchConfig(id: "accept-edits", name: "Accept edits", arguments: [LaunchArgument(flag: "--mode", value: "accept-edits")], environment: []),
                LaunchConfig(id: "auto", name: "Auto", arguments: [LaunchArgument(flag: "--mode", value: "auto")], environment: []),
                LaunchConfig(id: "sandbox", name: "Sandbox", arguments: [LaunchArgument(flag: "--sandbox", value: nil)], environment: []),
                LaunchConfig(id: "remote-control", name: "Remote Control", arguments: [LaunchArgument(flag: "--remote-control", value: nil)], environment: []),
                LaunchConfig(id: "max-effort", name: "Max effort", arguments: [LaunchArgument(flag: "--effort", value: "max")], environment: []),
                LaunchConfig(id: "skip-permissions", name: "Skip permissions", arguments: [LaunchArgument(flag: "--dangerously-skip-permissions", value: nil)], environment: []),
            ]
        }
    }
}
