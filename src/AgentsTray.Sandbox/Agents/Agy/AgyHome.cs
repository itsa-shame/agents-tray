using System.Text.Json.Nodes;

namespace AgentsTray.Sandbox.Agents.Agy;

/// <summary>
///     The Antigravity CLI's folder: <c>--gemini_dir</c>, else &lt;home&gt;/.gemini (the user profile on Windows), with the
///     CLI's own files under <c>antigravity-cli</c>.
/// </summary>
public sealed record AgyHome(string GeminiDir)
{
    public string CliDir => Path.Combine(GeminiDir, "antigravity-cli");

    public string SettingsFile => Path.Combine(CliDir, "settings.json");

    public string LastConversationsFile => Path.Combine(CliDir, "cache", "last_conversations.json");

    public string HistoryFile => Path.Combine(CliDir, "history.jsonl");

    public string ConversationsDir => Path.Combine(CliDir, "conversations");

    public string TokenFile => Path.Combine(CliDir, "antigravity-oauth-token");

    public static AgyHome For(string home, string? geminiDir)
    {
        return new AgyHome(!string.IsNullOrEmpty(geminiDir) && Path.IsPathFullyQualified(geminiDir)
            ? geminiDir
            : Path.Combine(home, ".gemini"));
    }

    /// <summary>A setting of settings.json (a top-level value); null when absent or unreadable.</summary>
    public JsonNode? Setting(string name)
    {
        try
        {
            return File.Exists(SettingsFile) ? JsonNode.Parse(File.ReadAllText(SettingsFile))?[name] : null;
        }
        catch (Exception error) when (error is IOException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>The conversation now newest in a workspace folder (used by <c>agy -c</c>).</summary>
    public void SetLastConversation(string cwd, string conversationId)
    {
        JsonObject map;
        try
        {
            map = File.Exists(LastConversationsFile)
                ? JsonNode.Parse(File.ReadAllText(LastConversationsFile)) as JsonObject ?? []
                : [];
        }
        catch (System.Text.Json.JsonException)
        {
            map = [];
        }

        map[cwd] = conversationId;
        AtomicFile.Write(LastConversationsFile, map.ToJsonString());
    }
}
