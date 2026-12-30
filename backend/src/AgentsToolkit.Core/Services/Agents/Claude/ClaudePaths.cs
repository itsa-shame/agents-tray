using System.Text.RegularExpressions;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>
///     Where Claude Code keeps its own files: a configuration folder (~/.claude, CLAUDE_CONFIG_DIR, a subscription's
///     folder) and its <c>.claude.json</c>, which sits beside ~/.claude in the home folder and inside a folder given as
///     CLAUDE_CONFIG_DIR.
/// </summary>
public sealed partial record ClaudePaths(string ConfigDir)
{
    /// <summary>
    ///     .claude.json: the account (<c>oauthAccount</c>), personal MCP servers, trusted folders. Inside
    ///     <see cref="ConfigDir" /> unless that is the default ~/.claude (<see cref="Resolve" />).
    /// </summary>
    public string GlobalConfigFile { get; init; } = Path.Combine(ConfigDir, ".claude.json");

    public string SessionsDir => Path.Combine(ConfigDir, "sessions");

    /// <summary>The .claude.json of a configuration folder: this one's own, inside any other folder.</summary>
    public string GlobalConfigFileOf(string configDir)
    {
        return SameFolder(configDir, ConfigDir) ? GlobalConfigFile : Path.Combine(configDir, ".claude.json");
    }

    private static bool SameFolder(string one, string other)
    {
        return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(one)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(other)),
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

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
            : new ClaudePaths(Path.Combine(userHome, ".claude"))
                { GlobalConfigFile = Path.Combine(userHome, ".claude.json") };
    }

    public static ClaudePaths Default()
    {
        return Resolve(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"), Host.HomeDirectory());
    }

    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NonAlphanumeric();
}