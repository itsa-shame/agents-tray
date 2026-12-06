using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using AgentsTray.Protocol.Json;

namespace AgentsTray.Protocol.Rpc;

/// <summary>
///     One JSON-RPC 2.0 connection over a stream, either end: one message per line, written in the order they were
///     sent. A request that arrives is handed to <see cref="RpcHandlers.Request" /> on the reading thread, in the order
///     it came, and its answer is sent when the task the handler returned ends; what a handler sends meanwhile (a
///     notification) goes out before that answer. A notification is handed to <see cref="RpcHandlers.Notification" />
///     on the reading thread too, before any later message. When the stream ends, every call still waiting fails with
///     <see cref="BackendErrorCode.Unavailable" />.
/// </summary>
public sealed class RpcConnection : IAsyncDisposable
{
    /// <summary>Ends when the peer has gone (the stream ended or failed) or the connection was disposed.</summary>
    public Task Completion => _completion.Task;

    /// <summary>The longest message read: the history list is the largest answer.</summary>
    public const int MaxMessageBytes = 32 * 1024 * 1024;

    private const string Version = "2.0";

    private readonly CancellationTokenSource _closing = new();
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly RpcHandlers _handlers;
    private readonly Channel<byte[]> _outgoing = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions
        { SingleReader = true });
    private readonly ConcurrentDictionary<long, TaskCompletionSource<JsonElement>> _pending = new();
    private readonly Stream _stream;
    private long _nextId;
    private int _started;

    public RpcConnection(Stream stream, RpcHandlers? handlers = null)
    {
        _stream = stream;
        _handlers = handlers ?? new RpcHandlers();
    }

    public async ValueTask DisposeAsync()
    {
        await _closing.CancelAsync().ConfigureAwait(false);
        _outgoing.Writer.TryComplete();
        await _stream.DisposeAsync().ConfigureAwait(false);
        Close();
    }

    /// <summary>Starts reading and writing; once.</summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) return;

        _ = Task.Run(WriteLoopAsync);
        _ = Task.Run(ReadLoopAsync);
    }

    /// <summary>A request; its result read as <typeparamref name="T" />, or its error as a <see cref="BackendException" />.</summary>
    public async Task<T> CallAsync<T>(string method, object? parameters, CancellationToken cancel = default)
    {
        var result = await CallRawAsync(method, parameters, cancel).ConfigureAwait(false);
        try
        {
            return result.Deserialize<T>(ProtocolJson.Options)
                   ?? throw new BackendException(BackendErrorCode.Failed, $"{method}: the answer is empty.");
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new BackendException(BackendErrorCode.Failed, $"{method}: the answer does not read: {error.Message}",
                error);
        }
    }

    /// <summary>A request whose result may be null (JSON null): null then.</summary>
    public async Task<T?> CallOptionalAsync<T>(string method, object? parameters, CancellationToken cancel = default)
        where T : class
    {
        var result = await CallRawAsync(method, parameters, cancel).ConfigureAwait(false);
        if (result.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;

        try
        {
            return result.Deserialize<T>(ProtocolJson.Options);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new BackendException(BackendErrorCode.Failed, $"{method}: the answer does not read: {error.Message}",
                error);
        }
    }

    /// <summary>A request whose result does not matter, only that it succeeded.</summary>
    public async Task CallAsync(string method, object? parameters, CancellationToken cancel = default)
    {
        await CallRawAsync(method, parameters, cancel).ConfigureAwait(false);
    }

    /// <summary>A notification: sent, never answered.</summary>
    public void Notify(string method, object? parameters)
    {
        Send(writer =>
        {
            writer.WriteString("method", method);
            WriteParams(writer, parameters);
        });
    }

    private async Task<JsonElement> CallRawAsync(string method, object? parameters, CancellationToken cancel)
    {
        if (Completion.IsCompleted) throw Gone();

        var id = Interlocked.Increment(ref _nextId);
        var answer = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = answer;
        try
        {
            Send(writer =>
            {
                writer.WriteNumber("id", id);
                writer.WriteString("method", method);
                WriteParams(writer, parameters);
            });
            // The connection may have closed while the request was queued: Close ran before it was pending.
            if (Completion.IsCompleted) answer.TrySetException(Gone());

            return await answer.Task.WaitAsync(cancel).ConfigureAwait(false);
        }
        finally
        {
            _pending.TryRemove(KeyValuePair.Create(id, answer));
        }
    }

    private async Task ReadLoopAsync()
    {
        var reader = new LineReader(_stream, MaxMessageBytes);
        try
        {
            while (await reader.ReadLineAsync(_closing.Token).ConfigureAwait(false) is { } line)
                if (line.Length > 0)
                    Receive(line);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or ObjectDisposedException
                                          or OperationCanceledException)
        {
            // The peer went, or the connection was disposed: either way it is over.
        }
        finally
        {
            Close();
        }
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            await foreach (var message in _outgoing.Reader.ReadAllAsync(_closing.Token).ConfigureAwait(false))
            {
                await _stream.WriteAsync(message, _closing.Token).ConfigureAwait(false);
                await _stream.FlushAsync(_closing.Token).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException)
        {
            Close();
        }
    }

    private void Receive(byte[] line)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            SendError(null, RpcErrorCodes.ParseError, "The message is not JSON.");
            return;
        }

        using (document)
        {
            var message = document.RootElement;
            if (message.ValueKind != JsonValueKind.Object)
            {
                SendError(null, RpcErrorCodes.InvalidRequest, "A message is an object.");
                return;
            }

            var hasId = message.TryGetProperty("id", out var id);
            if (message.TryGetProperty("method", out var method) && method.ValueKind == JsonValueKind.String)
            {
                var parameters = new RpcParams(message.TryGetProperty("params", out var p) ? p.Clone() : default);
                if (hasId)
                    Serve(id.Clone(), method.GetString()!, parameters);
                else
                    _handlers.Notification?.Invoke(method.GetString()!, parameters);
            }
            else if (hasId && id.TryGetInt64(out var answered) && _pending.TryGetValue(answered, out var waiting))
            {
                if (message.TryGetProperty("error", out var error))
                    waiting.TrySetException(ToException(error));
                else
                    waiting.TrySetResult(message.TryGetProperty("result", out var result) ? result.Clone() : default);
            }
        }
    }

    /// <summary>Hands a request to the handler now, and answers when it is done.</summary>
    private void Serve(JsonElement id, string method, RpcParams parameters)
    {
        Task<JsonElement?> work;
        try
        {
            work = _handlers.Request?.Invoke(method, parameters, _closing.Token)
                   ?? throw RpcException.UnknownMethod(method);
        }
        catch (Exception error)
        {
            work = Task.FromException<JsonElement?>(error);
        }

        _ = AnswerAsync(id, method, work);
    }

    private async Task AnswerAsync(JsonElement id, string method, Task<JsonElement?> work)
    {
        try
        {
            var result = await work.ConfigureAwait(false);
            Send(writer =>
            {
                WriteId(writer, id);
                writer.WritePropertyName("result");
                if (result is { } value) value.WriteTo(writer);
                else writer.WriteNullValue();
            });
        }
        catch (BackendException error)
        {
            SendError(id, RpcErrorCodes.Backend, error.Message,
                JsonNamingPolicy.CamelCase.ConvertName(error.Code.ToString()));
        }
        catch (RpcException error)
        {
            SendError(id, error.Code, error.Message);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            _handlers.Error?.Invoke(method, error);
            SendError(id, RpcErrorCodes.InternalError, $"{method} failed: {error.GetType().Name}");
        }
    }

    private void SendError(JsonElement? id, int code, string message, string? kind = null)
    {
        Send(writer =>
        {
            if (id is { } value) WriteId(writer, value);
            else writer.WriteNull("id");

            writer.WriteStartObject("error");
            writer.WriteNumber("code", code);
            writer.WriteString("message", message);
            if (kind is not null)
            {
                writer.WriteStartObject("data");
                writer.WriteString("kind", kind);
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        });
    }

    private void Send(Action<Utf8JsonWriter> body)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("jsonrpc", Version);
            body(writer);
            writer.WriteEndObject();
        }

        buffer.WriteByte((byte)'\n');
        // A connection that has closed takes nothing more; its calls have failed already.
        _outgoing.Writer.TryWrite(buffer.ToArray());
    }

    /// <summary>
    ///     The parameters: an anonymous object (<c>new { agent, id }</c>) one property each, written as the property's
    ///     declared type in camelCase (the protocol's JSON leaves read-only properties out, which an anonymous type's all
    ///     are); any other value as it is.
    /// </summary>
    private static void WriteParams(Utf8JsonWriter writer, object? parameters)
    {
        if (parameters is null) return;

        writer.WritePropertyName("params");
        var type = parameters.GetType();
        if (!IsAnonymous(type))
        {
            JsonSerializer.Serialize(writer, parameters, type, ProtocolJson.Options);
            return;
        }

        writer.WriteStartObject();
        foreach (var property in type.GetProperties())
        {
            writer.WritePropertyName(JsonNamingPolicy.CamelCase.ConvertName(property.Name));
            JsonSerializer.Serialize(writer, property.GetValue(parameters), property.PropertyType, ProtocolJson.Options);
        }

        writer.WriteEndObject();
    }

    private static bool IsAnonymous(Type type)
    {
        return type.IsDefined(typeof(CompilerGeneratedAttribute), false) && type.Name.Contains("AnonymousType",
            StringComparison.Ordinal);
    }

    private static void WriteId(Utf8JsonWriter writer, JsonElement id)
    {
        writer.WritePropertyName("id");
        id.WriteTo(writer);
    }

    private static BackendException ToException(JsonElement error)
    {
        var message = error.TryGetProperty("message", out var text) && text.ValueKind == JsonValueKind.String
            ? text.GetString()!
            : "The backend failed.";
        var code = error.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object &&
                   data.TryGetProperty("kind", out var kind) && kind.ValueKind == JsonValueKind.String &&
                   Enum.TryParse<BackendErrorCode>(kind.GetString(), true, out var parsed)
            ? parsed
            : BackendErrorCode.Failed;
        return new BackendException(code, message);
    }

    private static BackendException Gone()
    {
        return new BackendException(BackendErrorCode.Unavailable, "The backend closed the connection.");
    }

    private void Close()
    {
        _outgoing.Writer.TryComplete();
        foreach (var waiting in _pending.Values) waiting.TrySetException(Gone());
        _completion.TrySetResult();
    }
}
