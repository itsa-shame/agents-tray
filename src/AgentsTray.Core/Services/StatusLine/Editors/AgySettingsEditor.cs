using System.Text.Json.Nodes;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.StatusLine.Models;

namespace AgentsTray.Core.Services.StatusLine.Editors;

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