using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Cli.Mcp;

/// <summary><c>open_session</c>: <see cref="ITrayLink.OpenSessionAsync" /> for the agent that calls it.</summary>
/// <param name="onServer">The agent that calls runs on a server: the session opens there, with no window.</param>
/// <param name="maySend">The user lets the agent send the prompt too.</param>
internal sealed class OpenSessionTool(ITray tray, bool onServer = false, bool maySend = false) : IMcpTool
{
    private const string Send = "send";

    public string Name => "open_session";

    private const string Here = "in a terminal on the user's computer";

    private const string Waits =
        "The prompt is NOT sent: the user reads it, may change it, and sends it. Nothing comes back from the new session.";

    private const string WaitsOrGoes =
        "The prompt waits there for the user, who reads it, may change it, and sends it. With \"send\": true it is sent at once and the new agent starts to work, spending its subscription's limit; do that only when the user asked for the work to start without them. Nothing comes back from the new session.";

    private const string OnServer =
        "on this server; the user finds it in the Agents Toolkit's list of sessions and opens a terminal on it from there";

    public string Description =>
        $"""
        Opens a new full session of a coding agent {(onServer ? OnServer : Here)}, with a prompt typed into its input. {(maySend ? WaitsOrGoes : Waits)}
        Use it when the user asks for a separate session or to hand work over to another agent. Do not use it for work you can do yourself or give to a subagent, and open one session per task.
        The new agent sees nothing of this conversation. Write the prompt so that it stands alone: the goal, the full paths, what is decided and already tried, what must not be touched, and what the result should be. Keep secrets out of it.
        Afterwards tell the user which session you opened and whether the prompt waits there for them to send.
        """;

    public JsonObject InputSchema
    {
        get
        {
            var schema = SessionArguments.Schema("The text for the session's input, complete in itself.");
            if (maySend)
                schema["properties"]![Send] = new JsonObject
                {
                    ["type"] = "boolean",
                    ["description"] = "Send the prompt at once. Left out: it waits for the user."
                };
            return schema;
        }
    }

    public bool ReadOnly => false;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        var asked = SessionArguments.Read(arguments);
        var send = arguments.Optional<bool>(Send);
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        var targets = backend.Targets;
        var (request, account) = asked.Resolve(targets);
        var opened = await backend.OpenSessionAsync(request, asked.Prompt, send).WaitAsync(cancel).ConfigureAwait(false);
        var server = account.IsLocal ? "" : $" on the server {targets.ServerName(account.MachineId!)}";
        var session = $"{AgentKinds.DisplayName(asked.Agent)} (subscription {account.Name}){server} in {asked.Folder}";
        return opened.Launch is LaunchOutcome.Started
            ? $"Opened {session}. {PromptText(opened, send)}{(onServer ? Detached : "")}"
            : throw new McpToolException($"Did not open {session}: {Reason(opened.Launch)}");
    }

    private const string Detached =
        " No terminal shows it yet: tell the user to open it from the Agents Toolkit's list of sessions.";

    private static string PromptText(OpenedSession opened, bool send)
    {
        var text = opened.Prompt switch
        {
            PromptOutcome.Sent => "The prompt was sent, and the agent works on it where the user can watch and step in.",
            PromptOutcome.Typed => "The prompt is in its input and waits for the user to send it.",
            PromptOutcome.Folded =>
                "The prompt is in its input, folded into a placeholder, and waits for the user to send it.",
            PromptOutcome.Waiting =>
                "The prompt is not in its input yet: the agent may be asking the user something first (trust the folder, sign in, update). It is typed" +
                (send ? " and sent" : "") + " as soon as the input is free; do not open the session again.",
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
            LaunchOutcome.FolderNotMapped =>
                "the folder has no copy on that server yet. Ask the user to start an agent there in this folder once from the tray, which copies it.",
            LaunchOutcome.AccessNotGiven =>
                "the user has not said what that server may have of this computer's. Ask them to start the agent there from the tray.",
            LaunchOutcome.Failed failed => failed.Error,
            _ => "the tray refused."
        };
    }
}
