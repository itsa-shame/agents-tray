using AgentsTray.Domain.Agents;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Commands;

/// <summary>The claude process the CLI launcher starts inside the terminal.</summary>
public static class ClaudeCommand
{
    /// <summary>Claude Code's variable for a long-lived token from <c>claude setup-token</c>.</summary>
    public const string TokenVariable = AgentLaunchNames.ClaudeTokenVariable;

    /// <summary>Tells the status-line helper which subscription the session runs on.</summary>
    public const string AccountVariable = AgentLaunchNames.TrayAccountVariable;

    /// <summary>Variables Codex sets for the tools of a session, and its npm launcher for the native binary.</summary>
    private static readonly HashSet<string> CodexSessionVariables =
    [
        "CODEX_THREAD_ID", "CODEX_SESSION_ID", "CODEX_TOOL_CALL_ID", "CODEX_VERSION", "CODEX_PERMISSION_PROFILE",
        "CODEX_SANDBOX", "CODEX_SANDBOX_NETWORK_DISABLED", "CODEX_MANAGED_PACKAGE_ROOT"
    ];

    /// <summary>Claude Code's variable for its configuration folder (settings, sessions, the login).</summary>
    public const string ConfigDirVariable = AgentLaunchNames.ClaudeConfigDirVariable;

    /// <param name="token">A token subscription's token; null for the main one and for one in a folder.</param>
    /// <param name="configDir">
    ///     A subscription in a folder of its own: its CLAUDE_CONFIG_DIR, with its own login. Null: the main folder (an
    ///     inherited CLAUDE_CONFIG_DIR stays, as it names Claude Code's own folder).
    /// </param>
    /// <param name="signIn">Sign in instead: <c>claude auth login</c> into the folder.</param>
    public static ProcessStartSpec For(string claudePath, string folder, string accountId, string? token,
        string? resumeSessionId, string? configDir = null, bool signIn = false)
    {
        var isMain = accountId == AccountsState.MainId;
        if (!isMain && string.IsNullOrEmpty(token) && configDir is null)
            throw new ArgumentException($"The subscription '{accountId}' needs a token or a folder.", nameof(token));

        if (signIn && token is not null)
            throw new ArgumentException("A token subscription has nothing to sign in to.", nameof(signIn));

        var environment = new Dictionary<string, string?>
        {
            // The main subscription is Claude Code's own login and a folder has its own, so an inherited token must not
            // override either.
            [TokenVariable] = isMain || configDir is not null ? null : token,
            [AccountVariable] = accountId
        };
        if (configDir is not null) environment[ConfigDirVariable] = configDir;

        string[] arguments = (signIn, resumeSessionId) switch
        {
            (true, _) => ["auth", "login"],
            (_, null) => [],
            _ => ["--resume", resumeSessionId]
        };
        return new ProcessStartSpec(claudePath, arguments, environment, folder);
    }

    /// <summary>
    ///     Variables a running agent session sets for its child processes: Claude Code's CLAUDECODE,
    ///     CLAUDE_PID, CLAUDE_CODE_SESSION_ID, CLAUDE_CODE_CHILD_SESSION…, Codex's CODEX_THREAD_ID,
    ///     CODEX_SANDBOX…, Antigravity's ANTIGRAVITY_CONVERSATION_ID, ANTIGRAVITY_CSRF_TOKEN… and its
    ///     plugin-hook PLUGIN_ROOT / PLUGIN_DATA. A new Claude agent started from such an environment
    ///     would think it is a child session and, among other things, stop saving its transcript; the
    ///     others would inherit a parent's sandbox or session markers. Variables the user set
    ///     persistently are kept.
    /// </summary>
    public static IReadOnlyList<string> InheritedSessionVariables(IEnumerable<string> names,
        Func<string, bool> isPersistent)
    {
        return names
            .Where(IsSessionMarker)
            .Where(name => !isPersistent(name))
            .ToList();
    }

    private static bool IsSessionMarker(string name)
    {
        return name is "CLAUDECODE" or "CLAUDE_PID" or "PLUGIN_ROOT" or "PLUGIN_DATA"
               || name.StartsWith("CLAUDE_CODE_", StringComparison.Ordinal)
               || CodexSessionVariables.Contains(name)
               || name.StartsWith("CODEX_MANAGED_BY_", StringComparison.Ordinal)
               || (name.StartsWith("ANTIGRAVITY_", StringComparison.Ordinal) &&
                   name != "ANTIGRAVITY_DISABLE_EMBEDDED_RIPGREP");
    }

    /// <summary>
    ///     What to drop before starting a terminal or an agent. Windows Terminal hands the caller's
    ///     environment to the new tab, so inherited session markers go (the persistent ones, read from
    ///     the registry, stay). On macOS and Linux every agent starts in a new terminal with a fresh
    ///     login shell, and CLAUDE_CODE_* settings from the shell profile are not distinguishable from
    ///     inherited ones, so nothing is dropped.
    /// </summary>
    public static IReadOnlyList<string> VariablesToDrop(HostOs os, IEnumerable<string> names)
    {
        return os == HostOs.Windows ? InheritedSessionVariables(names, IsPersistentVariable) : [];
    }

    /// <summary>
    ///     Whether the user or the machine defines the variable (as Explorer would pass it on). Windows only; in a sandbox
    ///     the user's variables are its file's and the machine defines none.
    /// </summary>
    public static bool IsPersistentVariable(string name)
    {
        var machine = Machine.Current;
        if (!machine.ReadsRegistry)
            return machine.UserEnvironmentFile is { } file && new FileUserEnvironment(file).Get(name) is not null;

        return Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) is not null
               || Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine) is not null;
    }
}