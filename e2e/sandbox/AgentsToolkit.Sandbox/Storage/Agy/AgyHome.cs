using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Storage.Agy;

/// <summary>
///     The Antigravity CLI's folder: <c>--gemini_dir</c>, else &lt;home&gt;/.gemini (the user profile on Windows), with the
///     CLI's own files under <c>antigravity-cli</c>: settings, the sign-in token, the prompt history, the conversations
///     and the last conversation of each workspace.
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
        catch (Exception error) when (error is IOException or JsonException)
        {
            return null;
        }
    }

    /// <summary>The sign-in as agy keeps it in its folder (an SSH session's way): the tokens and when access expires.</summary>
    public void SaveToken(string accessToken, JsonNode? refreshToken, DateTimeOffset expiry)
    {
        SharedFile.WriteAllTextAtomic(TokenFile, new JsonObject
        {
            ["access_token"] = accessToken,
            ["refresh_token"] = refreshToken?.DeepClone(),
            ["token_type"] = "Bearer",
            ["expiry"] = expiry.ToString("O")
        }.ToJsonString());
    }

    /// <summary>A typed prompt in the CLI's history, with the workspace it was typed in.</summary>
    public void AppendHistory(string text, string workspace)
    {
        JsonLines.Append(HistoryFile, new JsonObject
        {
            ["display"] = text, ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), ["workspace"] = workspace
        });
    }

    /// <summary>One message of a conversation (<c>conversations/&lt;id&gt;.jsonl</c>).</summary>
    public void AppendMessage(string conversationId, string role, string text)
    {
        JsonLines.Append(Path.Combine(ConversationsDir, conversationId + ".jsonl"),
            new JsonObject { ["role"] = role, ["text"] = text });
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
        catch (JsonException)
        {
            map = [];
        }

        map[cwd] = conversationId;
        SharedFile.WriteAllTextAtomic(LastConversationsFile, map.ToJsonString());
    }
}
