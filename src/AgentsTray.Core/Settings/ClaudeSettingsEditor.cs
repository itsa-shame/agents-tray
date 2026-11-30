using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Settings;

public enum StatusLineOutcome
{
    Added,
    AlreadySet,
    Conflict
}

/// <summary>Adds or removes the app's status-line command in Claude Code's settings.json, keeping the rest.</summary>
public static class ClaudeSettingsEditor
{
    private const string FileName = "Claude Code's settings file";

    public static (string Json, StatusLineOutcome Outcome) WithStatusLine(string? existingJson, string command)
    {
        return StatusLineJson.With(existingJson, command,
            new JsonObject { ["type"] = "command", ["command"] = command }, FileName);
    }

    public static (string Json, bool Removed) WithoutStatusLine(string existingJson, string command)
    {
        return StatusLineJson.Without(existingJson, command, FileName);
    }

    /// <summary>
    ///     Claude Code runs status-line commands through Git Bash on Windows, which treats unquoted
    ///     backslashes as escapes, so the path uses forward slashes.
    /// </summary>
    public static string CommandFor(string exePath)
    {
        var path = exePath.Replace('\\', '/');
        return (path.Contains(' ') ? $"\"{path}\"" : path) + " statusline";
    }
}

/// <summary>
///     Adds or removes the app's status-line command in the Antigravity CLI's settings.json
///     (~/.gemini/antigravity-cli). <c>stack_with_default</c> keeps the CLI's built-in status line: the
///     helper prints nothing, it only records the state.
/// </summary>
public static class AgySettingsEditor
{
    private const string FileName = "Antigravity CLI's settings file";

    public static (string Json, StatusLineOutcome Outcome) WithStatusLine(string? existingJson, string command)
    {
        return StatusLineJson.With(
            existingJson,
            command,
            new JsonObject { ["type"] = "command", ["command"] = command, ["stack_with_default"] = true },
            FileName);
    }

    public static (string Json, bool Removed) WithoutStatusLine(string existingJson, string command)
    {
        return StatusLineJson.Without(existingJson, command, FileName);
    }

    /// <summary>The CLI runs the command with <c>cmd /c</c> on Windows and <c>sh -c</c> elsewhere.</summary>
    public static string CommandFor(HostOs os, string exePath)
    {
        var program = os == HostOs.Windows
            ? exePath.Contains(' ') ? $"\"{exePath}\"" : exePath
            : ShellQuote.Posix(exePath);
        return program + " statusline --agent antigravity";
    }
}

/// <summary>The <c>statusLine</c> block of a JSON settings file: added only when free or already the app's own.</summary>
internal static class StatusLineJson
{
    private const string Key = "statusLine";
    private const string OwnMarker = "agents-tray-cli";

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static (string Json, StatusLineOutcome Outcome) With(string? existingJson, string command, JsonObject block,
        string fileName)
    {
        var root = ParseObject(existingJson, fileName);
        if (root[Key] is { } current)
        {
            var currentCommand = CommandOf(current);
            if (currentCommand == command) return (existingJson!, StatusLineOutcome.AlreadySet);

            if (currentCommand is null || !currentCommand.Contains(OwnMarker, StringComparison.OrdinalIgnoreCase))
                return (existingJson!, StatusLineOutcome.Conflict);
        }

        root[Key] = block;
        return (root.ToJsonString(WriteOptions), StatusLineOutcome.Added);
    }

    public static (string Json, bool Removed) Without(string existingJson, string command, string fileName)
    {
        var root = ParseObject(existingJson, fileName);
        if (root[Key] is not { } current || CommandOf(current) != command) return (existingJson, false);

        root.Remove(Key);
        return (root.ToJsonString(WriteOptions), true);
    }

    private static string? CommandOf(JsonNode node)
    {
        return node is JsonObject obj && obj["command"] is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : null;
    }

    private static JsonObject ParseObject(string? json, string fileName)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? throw new FormatException($"{fileName} is not a JSON object.");
        }
        catch (JsonException error)
        {
            throw new FormatException($"{fileName} is not valid JSON.", error);
        }
    }
}