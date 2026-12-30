using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>Where the Codex CLI keeps its files: CODEX_HOME, else ~/.codex.</summary>
public sealed record CodexPaths(string Home)
{
    /// <summary>Rollouts: sessions/YYYY/MM/DD/rollout-&lt;time&gt;-&lt;thread id&gt;.jsonl.</summary>
    public string SessionsDir => Path.Combine(Home, "sessions");

    /// <summary>Thread names set with /rename, one JSON line per change (the last one wins).</summary>
    public string SessionIndexFile => Path.Combine(Home, "session_index.jsonl");

    /// <summary>The login of the default (file) credential store: there once <c>codex login</c> succeeded.</summary>
    public string AuthFile => Path.Combine(Home, "auth.json");

    public static CodexPaths Resolve(string? homeVariable, string userHome)
    {
        return !string.IsNullOrWhiteSpace(homeVariable) && Path.IsPathFullyQualified(homeVariable)
            ? new CodexPaths(homeVariable)
            : new CodexPaths(Path.Combine(userHome, ".codex"));
    }

    public static CodexPaths Default()
    {
        return Resolve(Environment.GetEnvironmentVariable("CODEX_HOME"), Host.HomeDirectory());
    }
}