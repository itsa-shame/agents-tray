using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>A method whose calls decode into <typeparamref name="TRequest" />, and the handler that answers them.</summary>
internal sealed class DBusCommand<TRequest>(Func<TRequest, ValueTask<IDBusMessage>> handle) : IDBusCommand
    where TRequest : IDBusRequest<TRequest>
{
    /// <summary>
    ///     Decodes the body and lets the handler answer. A body that does not decode into the request is the caller's
    ///     mistake: InvalidArgs, and the handler never runs.
    /// </summary>
    public ValueTask<IDBusMessage> HandleAsync(IDBusReader body)
    {
        TRequest request;
        try
        {
            request = TRequest.Decode(body);
        }
        catch (InvalidDataException error)
        {
            return ValueTask.FromResult<IDBusMessage>(DBusError.InvalidArgs(error.Message));
        }

        return handle(request);
    }
}
