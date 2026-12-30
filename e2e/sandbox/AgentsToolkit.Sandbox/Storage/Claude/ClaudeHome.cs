using System.Text.RegularExpressions;

namespace AgentsToolkit.Sandbox.Storage.Claude;

/// <summary>
///     Claude Code's folder: CLAUDE_CONFIG_DIR, else &lt;home&gt;/.claude, and what lives in it; its .claude.json sits
///     inside a folder given as CLAUDE_CONFIG_DIR and beside ~/.claude otherwise.
/// </summary>
public sealed record ClaudeHome(string ConfigDir)
{
    public string GlobalConfigFile { get; init; } = Path.Combine(ConfigDir, ".claude.json");

    public string SessionsDir => Path.Combine(ConfigDir, "sessions");

    public string ProjectsDir => Path.Combine(ConfigDir, "projects");

    public string SettingsFile => Path.Combine(ConfigDir, "settings.json");

    public string HistoryFile => Path.Combine(ConfigDir, "history.jsonl");

    public string CredentialsFile => Path.Combine(ConfigDir, ".credentials.json");

    private static readonly Regex NotAlphanumeric = new("[^a-zA-Z0-9]");

    public static ClaudeHome For(string home)
    {
        var configured = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        return !string.IsNullOrEmpty(configured) && Path.IsPathFullyQualified(configured)
            ? new ClaudeHome(configured)
            : new ClaudeHome(Path.Combine(home, ".claude")) { GlobalConfigFile = Path.Combine(home, ".claude.json") };
    }

    public string SessionFile(int pid)
    {
        return Path.Combine(SessionsDir, $"{pid}.json");
    }

    /// <summary>A project's folder: its path with every character but letters and digits as '-'.</summary>
    public string TranscriptFile(string cwd, string sessionId)
    {
        return Path.Combine(ProjectsDir, NotAlphanumeric.Replace(cwd, "-"), sessionId + ".jsonl");
    }
}
