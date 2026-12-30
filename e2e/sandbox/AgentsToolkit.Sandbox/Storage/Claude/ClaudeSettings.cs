using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Storage.Claude;

/// <summary>
///     What Claude Code reads from its <c>settings.json</c> at start: the <c>env</c> block, which it applies over its own
///     environment, and plain settings (<c>autoUpdatesChannel</c>).
/// </summary>
public sealed class ClaudeSettings(JsonObject root)
{
    public static ClaudeSettings Read(ClaudeHome home)
    {
        try
        {
            return new ClaudeSettings(File.Exists(home.SettingsFile)
                ? JsonNode.Parse(File.ReadAllText(home.SettingsFile)) as JsonObject ?? []
                : []);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new ClaudeSettings([]);
        }
    }

    /// <summary>A variable as the session sees it: the settings' <c>env</c> over the process environment.</summary>
    public string? Variable(string name)
    {
        return root["env"]?[name] is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : Environment.GetEnvironmentVariable(name);
    }

    public string? Setting(string name)
    {
        return root[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
