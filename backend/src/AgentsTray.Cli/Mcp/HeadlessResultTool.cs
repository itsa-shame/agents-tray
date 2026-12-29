using System.Text.Json.Nodes;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Cli.Mcp;

/// <summary><c>headless_result</c>: <see cref="ILaunchApi.HeadlessRunAsync" />.</summary>
internal sealed class HeadlessResultTool(TrayConnection tray) : IMcpTool
{
    public string Name => "headless_result";

    public string Description =>
        "The answer of a run started with run_headless. Waits up to 45 seconds for it; while the run still works it says so, and you may call it again. Answers are kept for 6 hours while the tray runs.";

    public JsonObject InputSchema => RunId();

    public bool ReadOnly => true;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        var id = arguments.Get<string>("run");
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        return HeadlessText.Of(await backend.Launch.HeadlessRunAsync(id, HeadlessText.WaitSeconds).WaitAsync(cancel)
            .ConfigureAwait(false));
    }

    internal static JsonObject RunId()
    {
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["run"] = new JsonObject { ["type"] = "string", ["description"] = "The run's id, as run_headless gave it." }
            },
            ["required"] = new JsonArray("run")
        };
    }
}
