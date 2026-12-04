using System.Text.RegularExpressions;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Services.Agents.Claude;

/// <summary>Where Claude Code keeps its own files.</summary>
public sealed partial record ClaudePaths(string ConfigDir)
{
    public string SessionsDir => Path.Combine(ConfigDir, "sessions");

    public string ProjectsDir => Path.Combine(ConfigDir, "projects");

    public string HistoryFile => Path.Combine(ConfigDir, "history.jsonl");

    public string CredentialsFile => Path.Combine(ConfigDir, ".credentials.json");

    public string SettingsFile => Path.Combine(ConfigDir, "settings.json");

    /// <summary>Claude Code names a project folder after its path with every other character as '-'.</summary>
    public string ProjectDirFor(string cwd)
    {
        return Path.Combine(ProjectsDir, NonAlphanumeric().Replace(cwd, "-"));
    }

    public static ClaudePaths Resolve(string? configDirVariable, string userHome)
    {
        return !string.IsNullOrWhiteSpace(configDirVariable) && Path.IsPathFullyQualified(configDirVariable)
            ? new ClaudePaths(configDirVariable)
            : new ClaudePaths(Path.Combine(userHome, ".claude"));
    }

    public static ClaudePaths Default()
    {
        return Resolve(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"), Host.HomeDirectory());
    }

    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NonAlphanumeric();
}