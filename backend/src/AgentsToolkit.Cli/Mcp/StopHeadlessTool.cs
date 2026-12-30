using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Cli.Mcp;

/// <summary><c>stop_headless</c>: <see cref="ITrayLink.StopHeadlessAsync" />.</summary>
internal sealed class StopHeadlessTool(ITray tray) : IMcpTool
{
    public string Name => "stop_headless";

    public string Description =>
        "Stops a run started with run_headless, with everything it started. What it has changed on disk stays.";

    public JsonObject InputSchema => HeadlessResultTool.RunId();

    public bool ReadOnly => false;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        var id = arguments.Get<string>("run");
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        var run = await backend.StopHeadlessAsync(id).WaitAsync(cancel).ConfigureAwait(false);
        return run.State == HeadlessState.Stopped
            ? $"Run {run.Id} is stopped."
            : $"Run {run.Id} had ended already ({run.State}).";
    }
}
