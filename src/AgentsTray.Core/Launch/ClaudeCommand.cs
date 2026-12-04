using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Launch;

/// <summary>The claude process the CLI launcher starts inside the terminal.</summary>
public static class ClaudeCommand
{
    /// <summary>Claude Code's variable for a long-lived token from <c>claude setup-token</c>.</summary>
    public const string TokenVariable = "CLAUDE_CODE_OAUTH_TOKEN";

    /// <summary>Tells the status-line helper which subscription the session runs on.</summary>
    public const string AccountVariable = "AGENTS_TRAY_ACCOUNT";

    /// <summary>Variables Codex sets for the tools of a session, and its npm launcher for the native binary.</summary>
    private static readonly HashSet<string> CodexSessionVariables =
    [
        "CODEX_THREAD_ID", "CODEX_SESSION_ID", "CODEX_TOOL_CALL_ID", "CODEX_VERSION", "CODEX_PERMISSION_PROFILE",
        "CODEX_SANDBOX", "CODEX_SANDBOX_NETWORK_DISABLED", "CODEX_MANAGED_PACKAGE_ROOT"
    ];

    public static ProcessStartSpec For(string claudePath, string folder, string accountId, string? token,
        string? resumeSessionId)
    {
        var isMain = accountId == AccountsState.MainId;
        if (!isMain && string.IsNullOrEmpty(token))
            throw new ArgumentException($"The subscription '{accountId}' needs a token.", nameof(token));

        var environment = new Dictionary<string, string?>
        {
            // The main subscription is Claude Code's own login, so an inherited token must not override it.
            [TokenVariable] = isMain ? null : token,
            [AccountVariable] = accountId
        };
        string[] arguments = resumeSessionId is null ? [] : ["--resume", resumeSessionId];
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

    /// <summary>Whether the user or the machine defines the variable (as Explorer would pass it on). Windows only.</summary>
    public static bool IsPersistentVariable(string name)
    {
        return Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) is not null
               || Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine) is not null;
    }
}

/// <summary>Finds the claude executable: the native installer's ~/.local/bin first, then well-known places, then PATH.</summary>
public static class ClaudeLocator
{
    public static string ExecutableName(HostOs os)
    {
        return os == HostOs.Windows ? "claude.exe" : "claude";
    }

    public static string? Find(HostOs os, string home, string? pathVariable)
    {
        var name = ExecutableName(os);
        var candidates = WellKnown(os, home, name)
            .Concat((pathVariable ?? "").Split(Host.PathListSeparator(os))
                .Select(entry => entry.Trim().Trim('"'))
                .Where(IsUsable)
                .Select(directory => Path.Combine(directory, name)));
        return candidates.FirstOrDefault(File.Exists);
    }

    public static string? FindDefault()
    {
        return Find(Host.Current, Host.HomeDirectory(), Environment.GetEnvironmentVariable("PATH"));
    }

    /// <summary>A GUI app on macOS gets a minimal PATH, so the usual install places are tried first.</summary>
    private static IEnumerable<string> WellKnown(HostOs os, string home, string name)
    {
        yield return Path.Combine(home, ".local", "bin", name);
        if (os == HostOs.Windows) yield break;

        yield return Path.Combine(home, ".claude", "local", name);
        yield return Path.Combine("/opt", "homebrew", "bin", name);
        yield return Path.Combine("/usr", "local", "bin", name);
        yield return Path.Combine("/usr", "bin", name);
    }

    private static bool IsUsable(string directory)
    {
        try
        {
            return directory.Length > 0 && Path.IsPathFullyQualified(directory);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}