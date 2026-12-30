using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>
///     The tray's MCP server over standard input and output (<see href="https://modelcontextprotocol.io" />): its messages
///     are JSON-RPC 2.0, one a line, which the protocol's own <see cref="RpcConnection" /> speaks. It has tools only. A
///     tool that fails answers with <c>isError</c> and the reason, which the model reads; the log names tools, never
///     their arguments.
/// </summary>
/// <param name="place">Where the other agents run, as the model reads it.</param>
internal sealed class McpServer(IReadOnlyList<IMcpTool> tools, string version, ILogger logger,
    string place = "on the user's computer")
{
    /// <summary>The protocol's versions whose tools look as this server's do, the newest first.</summary>
    private static readonly string[] Versions = ["2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05"];

    /// <summary>Serves until the client closes the stream.</summary>
    public async Task RunAsync(Stream stream)
    {
        await using var connection = new RpcConnection(stream, new RpcHandlers
        {
            Request = HandleAsync,
            Error = (method, error) => logger.LogError(error, "mcp: {Method} failed", method)
        });
        connection.Start();
        await connection.Completion.ConfigureAwait(false);
    }

    private async Task<JsonElement?> HandleAsync(string method, RpcParams parameters, CancellationToken cancel)
    {
        JsonObject result = method switch
        {
            "initialize" => Initialize(parameters.Optional<string>("protocolVersion")),
            "ping" => [],
            "tools/list" => List(),
            "tools/call" => await CallAsync(parameters, cancel).ConfigureAwait(false),
            _ => throw RpcException.UnknownMethod(method)
        };
        return JsonSerializer.SerializeToElement(result);
    }

    private JsonObject Initialize(string? asked)
    {
        return new JsonObject
        {
            ["protocolVersion"] = Versions.Contains(asked) ? asked : Versions[0],
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
            ["serverInfo"] = new JsonObject { ["name"] = ToolsServer.Name, ["version"] = version },
            ["instructions"] =
                $"Works with other coding agents (Claude Code, Codex, Antigravity) {place} through the Agents Toolkit app. A session the user leads: open_session. An answer you need yourself: run_headless. A tool that is not listed was not allowed by the user."
        };
    }

    private JsonObject List()
    {
        return new JsonObject
        {
            ["tools"] = new JsonArray([
                .. tools.Select(tool => new JsonObject
                {
                    ["name"] = tool.Name,
                    ["description"] = tool.Description,
                    ["inputSchema"] = tool.InputSchema,
                    ["annotations"] = new JsonObject
                    {
                        ["readOnlyHint"] = tool.ReadOnly, ["destructiveHint"] = false, ["openWorldHint"] = false
                    }
                })
            ])
        };
    }

    private async Task<JsonObject> CallAsync(RpcParams parameters, CancellationToken cancel)
    {
        var name = parameters.Get<string>("name");
        var tool = tools.FirstOrDefault(tool => tool.Name == name) ?? throw RpcException.BadParams($"No tool {name}.");
        try
        {
            var text = await tool.CallAsync(new RpcParams(parameters.Optional<JsonElement>("arguments")), cancel)
                .ConfigureAwait(false);
            logger.LogInformation("mcp: {Tool} answered", name);
            return Text(text, false);
        }
        catch (Exception error) when (error is BackendException or RpcException or McpToolException)
        {
            logger.LogWarning("mcp: {Tool} refused: {Message}", name, error.Message);
            return Text(error.Message, true);
        }
    }

    private static JsonObject Text(string text, bool isError)
    {
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
            ["isError"] = isError
        };
    }
}
