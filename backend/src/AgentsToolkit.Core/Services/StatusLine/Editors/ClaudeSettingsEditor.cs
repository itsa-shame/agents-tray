using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Services.StatusLine.Editors;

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