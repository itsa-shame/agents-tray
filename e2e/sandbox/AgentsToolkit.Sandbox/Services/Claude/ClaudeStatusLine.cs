using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Claude.Models;
using AgentsToolkit.Sandbox.Storage.Claude;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Claude;

/// <summary>
///     Runs the status-line command from Claude Code's settings.json after a reply, as Claude Code does: the session's
///     JSON on stdin (session, model, folder, context window, rate limits), the session's environment, its folder.
/// </summary>
public sealed class ClaudeStatusLine(ClaudeHome home, ILogger<ClaudeStatusLine> logger)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public static JsonObject Input(ClaudeSessionFiles session, ClaudeState state)
    {
        var input = new JsonObject
        {
            ["session_id"] = session.SessionId,
            ["transcript_path"] = session.TranscriptPath,
            ["cwd"] = session.Cwd,
            ["model"] = new JsonObject { ["id"] = state.Model, ["display_name"] = state.Model },
            ["workspace"] = new JsonObject { ["current_dir"] = session.Cwd, ["project_dir"] = session.Cwd },
            ["context_window"] = new JsonObject
            {
                ["used_percentage"] = state.ContextWindow > 0
                    ? Math.Round(state.UsedTokens * 100.0 / state.ContextWindow, 1)
                    : 0,
                ["context_window_size"] = state.ContextWindow,
                ["current_usage"] = ClaudeSessionFiles.Usage(state.UsedTokens)
            }
        };
        if (state.Limits is not null) input["rate_limits"] = state.Limits.DeepClone();

        return input;
    }

    /// <summary>A command line as Claude Code's settings hold it: a program (quoted when it has spaces), then words.</summary>
    public static (string Program, IReadOnlyList<string> Arguments) Split(string command)
    {
        var text = command.Trim();
        string program;
        string rest;
        if (text.StartsWith('"'))
        {
            var end = text.IndexOf('"', 1);
            program = end > 0 ? text[1..end] : text[1..];
            rest = end > 0 ? text[(end + 1)..] : "";
        }
        else
        {
            var space = text.IndexOf(' ');
            program = space > 0 ? text[..space] : text;
            rest = space > 0 ? text[space..] : "";
        }

        return (program, rest.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The command's exit code; null when settings.json names no command or it could not start.</summary>
    public async Task<int?> RunAsync(ClaudeSessionFiles session, ClaudeState state)
    {
        if (Command() is not { } command) return null;

        var (program, arguments) = Split(command);
        var info = PipedProcess.StartInfo(program, session.Cwd);
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        var result = await PipedProcess.RunAsync(info, Input(session, state).ToJsonString(), Timeout);
        if (result is null)
            logger.LogDebug("Status line {Command} did not start", command);
        else
            logger.LogDebug("Status line {Command} exited with {ExitCode}; stderr: {Errors}", command, result.ExitCode,
                result.Error.Trim());

        return result?.ExitCode;
    }

    private string? Command()
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(home.SettingsFile))?["statusLine"]?["command"]?.GetValue<string>();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
                                          or InvalidOperationException)
        {
            return null;
        }
    }
}
