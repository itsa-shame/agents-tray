using System.Diagnostics;
using System.Text.Json.Nodes;

namespace AgentsTray.Sandbox.Agents.Claude;

/// <summary>
///     Runs the status-line command from Claude Code's settings.json after a reply, as Claude Code does: the session's
///     JSON on stdin (session, model, folder, context window, rate limits), the session's environment, its folder.
/// </summary>
public static class StatusLineRunner
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    /// <summary>The command's exit code; null when settings.json names no command or it could not start.</summary>
    public static async Task<int?> RunAsync(ClaudeHome home, ClaudeSession session, ClaudeState state)
    {
        if (Command(home) is not { } command) return null;

        var (program, arguments) = Split(command);
        var info = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = session.Cwd
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = Process.Start(info);
        if (process is null) return null;

        await process.StandardInput.WriteAsync(Input(session, state).ToJsonString());
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(Timeout);
        await process.WaitForExitAsync(timeout.Token);
        await Task.WhenAll(output, errors);
        return process.ExitCode;
    }

    public static JsonObject Input(ClaudeSession session, ClaudeState state)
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
                ["current_usage"] = ClaudeSession.Usage(state.UsedTokens)
            }
        };
        if (state.Limits is not null) input["rate_limits"] = state.Limits.DeepClone();

        return input;
    }

    private static string? Command(ClaudeHome home)
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(home.SettingsFile))?["statusLine"]?["command"]?.GetValue<string>();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException
                                          or InvalidOperationException)
        {
            return null;
        }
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
}
