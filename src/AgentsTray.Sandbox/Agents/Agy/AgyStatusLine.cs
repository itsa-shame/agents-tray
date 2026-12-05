using System.Diagnostics;
using System.Text.Json.Nodes;

namespace AgentsTray.Sandbox.Agents.Agy;

/// <summary>
///     Runs the status-line command from the CLI's settings.json on every state change, as agy does: through
///     <c>cmd /c</c> on Windows and <c>sh -c</c> elsewhere (so the command is the emulator's grandchild, which is how the
///     app's CLI finds the agy process above it), with the session's JSON on stdin.
/// </summary>
public static class AgyStatusLine
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    /// <summary>The command's exit code; null when settings.json names no command.</summary>
    public static async Task<int?> RunAsync(AgyHome home, string conversationId, string cwd, AgyStatus status,
        string version)
    {
        if (home.Setting("statusLine")?["command"]?.GetValue<string>() is not { Length: > 0 } command) return null;

        var info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe")
            : new ProcessStartInfo("/bin/sh");
        if (OperatingSystem.IsWindows())
        {
            // cmd /s /c "<command>": the quotes around the whole command are cmd's, the command keeps its own.
            info.Arguments = $"/d /s /c \"{command}\"";
        }
        else
        {
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add(command);
        }

        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardInput = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.WorkingDirectory = cwd;
        using var process = Process.Start(info);
        if (process is null) return null;

        await process.StandardInput.WriteAsync(Input(conversationId, cwd, status, version).ToJsonString());
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(Timeout);
        await process.WaitForExitAsync(timeout.Token);
        await Task.WhenAll(output, errors);
        return process.ExitCode;
    }

    /// <summary>The JSON agy pipes to the command (antigravity.google/docs/cli/statusline).</summary>
    public static JsonObject Input(string conversationId, string cwd, AgyStatus status, string version)
    {
        var input = new JsonObject
        {
            ["conversation_id"] = conversationId,
            ["conversation_title"] = status.Title,
            ["cwd"] = cwd,
            ["workspace"] = new JsonObject { ["current_dir"] = cwd, ["project_dir"] = cwd },
            ["agent_state"] = status.State,
            ["tool_confirmation_pending"] = status.ConfirmationPending,
            ["model"] = new JsonObject { ["id"] = status.Model, ["display_name"] = status.ModelName },
            ["context_window"] = new JsonObject
            {
                ["used_percentage"] = status.ContextWindow > 0
                    ? Math.Round(status.UsedTokens * 100.0 / status.ContextWindow, 1)
                    : 0,
                ["context_window_size"] = status.ContextWindow,
                ["current_usage"] = new JsonObject { ["input_tokens"] = status.UsedTokens }
            },
            ["version"] = version
        };
        if (status.Quota is not null) input["quota"] = status.Quota.DeepClone();
        if (status.PlanTier is not null) input["plan_tier"] = status.PlanTier;
        return input;
    }
}
