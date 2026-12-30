using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Storage;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.TestEngine.Channel;

/// <summary>
///     One client connection: JSON-RPC 2.0 requests in, one JSON object per line; answers and <c>journal</c>
///     notifications out on the same stream. Requests run concurrently (a long wait does not hold up the rest); writes
///     go out one at a time.
/// </summary>
public sealed class ControlSession(Stream stream, CommandTable commands, ActionJournal journal, ILogger logger)
{
    private static readonly UTF8Encoding Utf8 = new(false);
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Utf8, false, leaveOpen: true);
        using var subscription = journal.Subscribe(entry => _ = SendAsync(Notification("journal", entry)));
        var running = new List<Task>();
        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null) break;
            if (line.Length == 0) continue;

            running.Add(HandleAsync(line, cancellationToken));
            running.RemoveAll(task => task.IsCompleted);
        }

        await Task.WhenAll(running);
    }

    private static JsonObject Notification(string method, object payload)
    {
        return new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["method"] = method,
            ["params"] = JsonSerializer.SerializeToNode(payload, RpcJson.Options)
        };
    }

    private static JsonObject Answer(JsonNode? id, object? result)
    {
        return new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["result"] = JsonSerializer.SerializeToNode(result, RpcJson.Options)
        };
    }

    private static JsonObject Failure(JsonNode? id, int code, string message, object? data = null)
    {
        var error = new JsonObject { ["code"] = code, ["message"] = message };
        if (data is not null) error["data"] = JsonSerializer.SerializeToNode(data, RpcJson.Options);

        return new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = error };
    }

    private async Task HandleAsync(string line, CancellationToken cancellationToken)
    {
        JsonNode? id = null;
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("method", out var methodElement) ||
                methodElement.ValueKind != JsonValueKind.String)
            {
                await SendAsync(Failure(null, RpcErrorCodes.InvalidRequest, "A request needs a method."));
                return;
            }

            var hasId = root.TryGetProperty("id", out var idElement);
            if (hasId) id = JsonNode.Parse(idElement.GetRawText());

            var parameters = root.TryGetProperty("params", out var paramsElement)
                ? new RpcParams(paramsElement.Clone())
                : RpcParams.Empty;
            var result = await commands.InvokeAsync(methodElement.GetString()!, parameters, cancellationToken);
            if (hasId) await SendAsync(Answer(id, result));
        }
        catch (JsonException error)
        {
            await SendAsync(Failure(id, RpcErrorCodes.ParseError, error.Message));
        }
        catch (EngineException error)
        {
            await SendAsync(Failure(id, error.Code, error.Message, error.Details));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The engine is stopping; the client sees the connection close.
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            logger.LogError(error, "test engine: a request failed");
            await SendAsync(Failure(id, RpcErrorCodes.InternalError, error.Message, error.ToString()));
        }
    }

    private async Task SendAsync(JsonObject message)
    {
        var line = message.ToJsonString(RpcJson.Options) + "\n";
        await _writeGate.WaitAsync();
        try
        {
            await stream.WriteAsync(Utf8.GetBytes(line));
            await stream.FlushAsync();
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException)
        {
            logger.LogDebug(error, "test engine: could not write to a client that went away");
        }
        finally
        {
            _writeGate.Release();
        }
    }
}
