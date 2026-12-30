using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Agy.Models;
using AgentsToolkit.Sandbox.Storage.Agy;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Agy;

/// <summary>
///     Runs the status-line command from the CLI's settings.json on every state change, as agy does: through
///     <c>cmd /c</c> on Windows and <c>sh -c</c> elsewhere (so the command is the emulator's grandchild, which is how the
///     app's CLI finds the agy process above it), with the session's JSON on stdin.
/// </summary>
public sealed class AgyStatusLine(AgyHome home, ILogger<AgyStatusLine> logger)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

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

    /// <summary>The command's exit code; null when settings.json names no command or it could not start.</summary>
    public async Task<int?> RunAsync(string conversationId, string cwd, AgyStatus status, string version)
    {
        if (home.Setting("statusLine")?["command"]?.GetValue<string>() is not { Length: > 0 } command) return null;

        var info = Host.Current == HostOs.Windows
            ? PipedProcess.StartInfo(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", cwd)
            : PipedProcess.StartInfo("/bin/sh", cwd);
        if (Host.Current == HostOs.Windows)
        {
            // cmd /s /c "<command>": the quotes around the whole command are cmd's, the command keeps its own.
            info.Arguments = $"/d /s /c \"{command}\"";
        }
        else
        {
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add(command);
        }

        var result = await PipedProcess.RunAsync(info, Input(conversationId, cwd, status, version).ToJsonString(), Timeout);
        if (result is null)
            logger.LogDebug("Status line {Command} did not start", command);
        else
            logger.LogDebug("Status line {Command} ({State}) exited with {ExitCode}; stderr: {Errors}", command,
                status.State, result.ExitCode, result.Error.Trim());

        return result?.ExitCode;
    }
}
