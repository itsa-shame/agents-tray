using System.Text.Json.Nodes;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Cli.Mcp;

/// <summary><c>open_session</c>: <see cref="ILaunchApi.OpenSessionAsync" /> for the agent that calls it.</summary>
internal sealed class OpenSessionTool(TrayConnection tray) : IMcpTool
{
    public string Name => "open_session";

    public string Description =>
        """
        Opens a new full session of a coding agent in a terminal on the user's computer, with a prompt typed into its input. The prompt is NOT sent: the user reads it, may change it, and sends it. Nothing comes back from the new session.
        Use it when the user asks for a separate session or to hand work over to another agent. Do not use it for work you can do yourself or give to a subagent, and open one session per task.
        The new agent sees nothing of this conversation. Write the prompt so that it stands alone: the goal, the full paths, what is decided and already tried, what must not be touched, and what the result should be. Keep secrets out of it.
        Afterwards tell the user which session you opened and that the prompt waits there for them to send.
        """;

    public JsonObject InputSchema => SessionArguments.Schema("The text for the session's input, complete in itself.");

    public bool ReadOnly => false;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        var asked = SessionArguments.Read(arguments);
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        var (request, account) = asked.Resolve(backend.State);
        var opened = await backend.Launch.OpenSessionAsync(request, asked.Prompt).WaitAsync(cancel).ConfigureAwait(false);
        var session = $"{AgentKinds.DisplayName(asked.Agent)} (subscription {account.Name}) in {asked.Folder}";
        return opened.Launch is LaunchOutcome.Started
            ? $"Opened {session}. {PromptText(opened)}"
            : throw new McpToolException($"Did not open {session}: {Reason(opened.Launch)}");
    }

    private static string PromptText(OpenedSession opened)
    {
        var text = opened.Prompt switch
        {
            PromptOutcome.Typed => "The prompt is in its input and waits for the user to send it.",
            PromptOutcome.Folded =>
                "The prompt is in its input, folded into a placeholder, and waits for the user to send it.",
            PromptOutcome.Waiting =>
                "The prompt is not in its input yet: the agent may be asking the user something first (trust the folder, sign in, update). It is typed as soon as the input is free; do not open the session again.",
            PromptOutcome.Unsupported =>
                "The prompt was not typed: the tray cannot do that on this system. Give the user the prompt to paste.",
            PromptOutcome.NotOpened =>
                "No session showed up in time, so the prompt was not typed. Ask the user what they see before trying again.",
            _ => "The prompt did not get into its input. Give the user the prompt to paste; do not open the session again."
        };
        return opened.PromptFile is { } file
            ? $"{text} It was too long for the input, which names the file {file} instead."
            : text;
    }

    private static string Reason(LaunchOutcome outcome)
    {
        return outcome switch
        {
            LaunchOutcome.FolderMissing => "the folder does not exist.",
            LaunchOutcome.AgentNotFound missing => $"{missing.Command} is not installed.",
            LaunchOutcome.AppMissing app => $"the terminal or IDE chosen in the tray's settings ({app.AppId}) is gone.",
            LaunchOutcome.HelperMissing helper => $"{helper.Name} lacks the tray's plugin (the tray's settings install it).",
            LaunchOutcome.CliMissing => "the tray's command line tool is missing; the tray needs to be installed again.",
            LaunchOutcome.Failed failed => failed.Error,
            _ => "the tray refused."
        };
    }
}
