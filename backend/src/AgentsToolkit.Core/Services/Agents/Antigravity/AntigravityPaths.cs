using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     Where the Antigravity CLI keeps its files: ~/.gemini/antigravity-cli (on Windows under the user
///     profile; the CLI ignores HOME there). The ~/.gemini root is shared with the Antigravity app and IDE.
/// </summary>
public sealed record AntigravityPaths(string GeminiDir)
{
    public string CliDir => Path.Combine(GeminiDir, "antigravity-cli");

    /// <summary>The CLI's own settings, where the status-line command goes.</summary>
    public string SettingsFile => Path.Combine(CliDir, "settings.json");

    /// <summary>The newest conversation per workspace folder (used by <c>agy -c</c>).</summary>
    public string LastConversationsFile => Path.Combine(CliDir, "cache", "last_conversations.json");

    /// <summary>
    ///     What the CLI writes once it has worked, signed in: prompt history, conversations, their
    ///     summaries, and the token file it uses where there is no keyring (the keyring itself is not read).
    /// </summary>
    public IReadOnlyList<string> SignedInTraces =>
    [
        Path.Combine(CliDir, "history.jsonl"),
        Path.Combine(CliDir, "conversations"),
        Path.Combine(CliDir, "conversation_summaries.db"),
        Path.Combine(CliDir, "antigravity-oauth-token")
    ];

    public static AntigravityPaths For(string userHome)
    {
        return new AntigravityPaths(Path.Combine(userHome, ".gemini"));
    }

    public static AntigravityPaths Default()
    {
        return For(Host.HomeDirectory());
    }
}