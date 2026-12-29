using System.Text.Json.Nodes;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Cli.Mcp;

/// <summary><c>run_headless</c>: <see cref="ILaunchApi.RunHeadlessAsync" />, waiting a little for a quick answer.</summary>
internal sealed class RunHeadlessTool(TrayConnection tray) : IMcpTool
{
    public string Name => "run_headless";

    public string Description =>
        """
        Runs a coding agent without a terminal and returns its answer. The prompt is sent at once, without the user, and the run spends the subscription's limit.
        Use it when you need another agent's answer in this conversation: a second opinion, a review, a task for another model. Use open_session instead when the user is to lead or watch the work.
        The agent sees nothing of this conversation and can ask nobody: write a prompt that stands alone, with full paths and what the answer must contain. It may do what that agent's own settings and its launch configuration permit, changing files included, and what they do not permit is refused: say in the prompt what must not be changed, and name a configuration that fits (list_targets).
        A quick run answers here; a longer one returns its id for headless_result. The answer is another model's work: check it before you rely on it.
        """;

    public JsonObject InputSchema => SessionArguments.Schema("The task, complete in itself.");

    public bool ReadOnly => false;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        var asked = SessionArguments.Read(arguments);
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        var (request, _) = asked.Resolve(backend.State);
        var run = await backend.Launch.RunHeadlessAsync(request, asked.Prompt, Environment.ProcessId).WaitAsync(cancel)
            .ConfigureAwait(false);
        return HeadlessText.Of(await backend.Launch.HeadlessRunAsync(run.Id, HeadlessText.WaitSeconds).WaitAsync(cancel)
            .ConfigureAwait(false));
    }
}
