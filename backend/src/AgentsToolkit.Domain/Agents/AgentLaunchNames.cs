namespace AgentsToolkit.Domain.Agents;

/// <summary>
///     The names an agent's process is started with by the tray: the variables it sets and the flag it adds. The launch
///     configuration rules keep them out of a configuration; Core's launch commands set them.
/// </summary>
public static class AgentLaunchNames
{
    /// <summary>
    ///     Claude Code's token variable: cleared for every launch, since a token inherited from the environment would take
    ///     the place of the subscription's own sign-in.
    /// </summary>
    public const string ClaudeTokenVariable = "CLAUDE_CODE_OAUTH_TOKEN";

    /// <summary>The configuration folder of a Claude subscription in a folder of its own.</summary>
    public const string ClaudeConfigDirVariable = "CLAUDE_CONFIG_DIR";

    /// <summary>
    ///     Claude Code's switch for Claude in Chrome (<c>1</c>: on), set for a subscription with a browser profile; a
    ///     configuration's <c>--no-chrome</c> still wins.
    /// </summary>
    public const string ClaudeChromeVariable = "CLAUDE_CODE_ENABLE_CFC";

    /// <summary>The subscription a Claude session runs under, read back by the status line.</summary>
    public const string TrayAccountVariable = "AGENTS_TOOLKIT_ACCOUNT";

    /// <summary>The Codex folder of a subscription besides the main one.</summary>
    public const string CodexHomeVariable = "CODEX_HOME";

    /// <summary>
    ///     What Antigravity reads as an SSH session, so it keeps the login in a file in its folder instead of the
    ///     one keyring entry every agy of the user shares: a loopback "client port server port" as sshd sets it.
    /// </summary>
    public const string SshVariable = "SSH_CONNECTION";

    public const string SshValue = "127.0.0.1 0 127.0.0.1 22";

    /// <summary>Antigravity's flag for its folder (~/.gemini by default); not in its help, but parsed.</summary>
    public const string GeminiDirFlag = "--gemini_dir";

    /// <summary>The variable that stops the Antigravity CLI's own updates (the update freeze).</summary>
    public const string AgyAutoUpdateVariable = "AGY_CLI_DISABLE_AUTO_UPDATE";
}
