using System.Text.RegularExpressions;

namespace AgentsTray.Sandbox.Storage.Claude;

/// <summary>Claude Code's folder: CLAUDE_CONFIG_DIR, else &lt;home&gt;/.claude, and what lives in it.</summary>
public sealed record ClaudeHome(string ConfigDir)
{
    public string SessionsDir => Path.Combine(ConfigDir, "sessions");

    public string ProjectsDir => Path.Combine(ConfigDir, "projects");

    public string SettingsFile => Path.Combine(ConfigDir, "settings.json");

    public string HistoryFile => Path.Combine(ConfigDir, "history.jsonl");

    private static readonly Regex NotAlphanumeric = new("[^a-zA-Z0-9]");

    public static ClaudeHome For(string home)
    {
        var configured = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        return new ClaudeHome(!string.IsNullOrEmpty(configured) && Path.IsPathFullyQualified(configured)
            ? configured
            : Path.Combine(home, ".claude"));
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
