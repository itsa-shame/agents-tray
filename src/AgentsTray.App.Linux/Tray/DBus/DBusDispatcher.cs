using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard;
using AgentsTray.App.Linux.Tray.DBus.Standard.Requests;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;
using Microsoft.Extensions.Logging;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     The base of an object this app exports on the session bus (the tray icon, its menu). Listen: Tmds hands it each
///     call to its path, and the command the derived class registered for the call's interface and member
///     (<see cref="Register{TRequest}(Func{TRequest, IDBusMessage})" />) answers it, or an error when there is none.
///     Introspect and org.freedesktop.DBus.Properties are answered here, from <see cref="Properties" />.
///     Send: the object's signals, its calls to others and its subscriptions to others' signals.
/// </summary>
internal abstract class DBusDispatcher : IPathMethodHandler
{
    /// <summary>The &lt;interface&gt; element of the introspection data.</summary>
    public ReadOnlyMemory<byte> InterfaceXml { get; }

    protected ILogger Logger { get; }

    /// <summary>The object's own interface, e.g. com.canonical.dbusmenu.</summary>
    public string Interface { get; }

    public string Path { get; }

    public bool HandlesChildPaths => false;

    /// <summary>The command of each method, by interface and member.</summary>
    private readonly Dictionary<(string Interface, string Member), IDBusCommand> _commands = [];

    private DBusConnection? _connection;


    protected DBusDispatcher(string path, string interfaceName, ReadOnlyMemory<byte> interfaceXml, ILogger logger)
    {
        Path = path;
        Interface = interfaceName;
        InterfaceXml = interfaceXml;
        Logger = logger;
        Register<GetPropertyRequest>(Get);
        Register<GetAllPropertiesRequest>(GetAll);
        Register<SetPropertyRequest>(Set);
    }


    /// <summary>
    ///     Listen: Tmds calls this with each call to the path. The command of the call's method answers it, and the
    ///     answer goes back; a command that throws still gets an answer, and the connection stays up.
    /// </summary>
    public async ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            // The GNOME AppIndicator extension reads the methods from here: without Activate it never activates.
            context.ReplyIntrospectXml([IntrospectionXml.DBusProperties, InterfaceXml]);
            return;
        }

        var request = context.Request;
        var member = request.MemberAsString ?? "";
        try
        {
            // The body is read before the first await: Tmds may reuse the message afterwards.
            Reply(context, await HandleAsync(request.InterfaceAsString, member, new DBusBodyReader(DBusWire.Read(request))));
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            Logger.LogError(error, "D-Bus: {Member} on {Path} failed", member, Path);
            if (context is { ReplySent: false, NoReplyExpected: false })
            {
                var failed = DBusError.Failed(error.Message);
                context.ReplyError(failed.Name, failed.Message);
            }
        }
    }

    /// <summary>
    ///     Puts the object on the bus: the calls to its path come here, its signals and calls go out through the
    ///     connection.
    /// </summary>
    public void Export(DBusConnection connection)
    {
        _connection = connection;
        connection.AddMethodHandler(this);
    }

    /// <summary>
    ///     The answer to a call: what the command of its method returns, or UnknownMethod when the object has no such
    ///     method. A call without an interface means the object's own, as the specification allows.
    /// </summary>
    internal ValueTask<IDBusMessage> HandleAsync(string? interfaceName, string member, IDBusReader body)
    {
        var key = (string.IsNullOrEmpty(interfaceName) ? Interface : interfaceName, member);
        return _commands.TryGetValue(key, out var command)
            ? command.HandleAsync(body)
            : ValueTask.FromResult<IDBusMessage>(DBusError.UnknownMethod(interfaceName, member));
    }

    /// <summary>The interface's read-only properties as they are now.</summary>
    protected abstract IReadOnlyList<DBusProperty> Properties();

    /// <summary>Registers the command of a method: its calls decode into <typeparamref name="TRequest" />.</summary>
    protected void Register<TRequest>(Func<TRequest, IDBusMessage> handle)
        where TRequest : IDBusRequest<TRequest>
    {
        Register<TRequest>(request => ValueTask.FromResult(handle(request)));
    }

    /// <summary>Registers the command of a method with an asynchronous handler; a method has one command.</summary>
    protected void Register<TRequest>(Func<TRequest, ValueTask<IDBusMessage>> handle)
        where TRequest : IDBusRequest<TRequest>
    {
        _commands.Add((TRequest.Interface, TRequest.Member), new DBusCommand<TRequest>(handle));
    }

    /// <summary>Sends a signal from this object; before <see cref="Export" /> there is nobody to tell.</summary>
    protected void Emit<TSignal>(TSignal signal)
        where TSignal : IDBusSignal<TSignal>
    {
        if (_connection is not { } connection) return;

        var body = DBusBody.Of(signal);
        var writer = connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null, Path, TSignal.Interface, TSignal.Member, SignatureOf(body));
            DBusWire.Write(ref writer, body.Values);
            connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Calls a method elsewhere; an error reply is <see cref="DBusErrorReplyException" />.</summary>
    protected async Task<TResponse> CallAsync<TResponse>(IDBusCall<TResponse> call)
        where TResponse : IDBusMessage<TResponse>
    {
        var connection = Connected();
        var message = MethodCall(connection, call.Target, call);
        return await connection.CallMethodAsync(message,
            static (reply, _) => TResponse.Decode(new DBusBodyReader(DBusWire.Read(reply))));
    }

    /// <summary>
    ///     Calls the handler, on a thread-pool thread, with each signal of that type that matches, until the result is
    ///     disposed. A signal is followed directly rather than through Tmds' NameOwnerWatcher: its
    ///     GetOwnerChangedCancellationToken leaves a task that faults unobserved when the connection closes.
    /// </summary>
    protected async Task<IDisposable> SubscribeAsync<TSignal>(DBusMatch match, Action<TSignal> handler)
        where TSignal : IDBusSignal<TSignal>
    {
        var rule = new MatchRule
        {
            Type = MessageType.Signal,
            Sender = match.Sender,
            Path = match.Path,
            Interface = TSignal.Interface,
            Member = TSignal.Member,
            Arg0 = match.Arg0
        };
        return await Connected().AddMatchAsync(
            rule,
            static (message, _) => TSignal.Decode(new DBusBodyReader(DBusWire.Read(message))),
            notification =>
            {
                if (notification.HasValue)
                    handler(notification.Value);
                else if (notification.CompletionReason is { } error)
                    // A normal dispose completes with no reason.
                    Logger.LogError(error, "D-Bus: stopped following the {Signal} signal", TSignal.Member);
            },
            false);
    }

    private static void Reply(MethodContext context, IDBusMessage reply)
    {
        if (context.NoReplyExpected) return;

        if (reply is DBusError error)
        {
            context.ReplyError(error.Name, error.Message);
            return;
        }

        var body = DBusBody.Of(reply);
        var writer = context.CreateReplyWriter(SignatureOf(body));
        try
        {
            DBusWire.Write(ref writer, body.Values);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static MessageBuffer MethodCall(DBusConnection connection, DBusTarget target, IDBusMessage call)
    {
        var body = DBusBody.Of(call);
        var writer = connection.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(target.Destination, target.Path, target.Interface, target.Member,
                SignatureOf(body));
            DBusWire.Write(ref writer, body.Values);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>A body's signature for a message header: none for an empty body.</summary>
    private static string? SignatureOf(DBusBody body)
    {
        return body.Signature.Length > 0 ? body.Signature : null;
    }

    private static DBusProperty? Find(IReadOnlyList<DBusProperty> properties, string name)
    {
        return properties.FirstOrDefault(property => property.Name == name);
    }

    private IDBusMessage Get(GetPropertyRequest request)
    {
        return PropertiesOf(request.InterfaceName) is not { } properties
            ? DBusError.UnknownInterface(request.InterfaceName)
            : Find(properties, request.PropertyName) is { } property
                ? new PropertyResponse(property.Value)
                : DBusError.UnknownProperty(request.PropertyName);
    }

    private IDBusMessage GetAll(GetAllPropertiesRequest request)
    {
        return PropertiesOf(request.InterfaceName) is { } properties
            ? new PropertiesResponse(properties)
            : DBusError.UnknownInterface(request.InterfaceName);
    }

    private IDBusMessage Set(SetPropertyRequest request)
    {
        return PropertiesOf(request.InterfaceName) is not { } properties
            ? DBusError.UnknownInterface(request.InterfaceName)
            : Find(properties, request.PropertyName) is null
                ? DBusError.UnknownProperty(request.PropertyName)
                : DBusError.PropertyReadOnly(request.PropertyName);
    }

    /// <summary>
    ///     The properties an interface has on this object, or null when it has no such interface. An empty name stands for
    ///     any, as the specification allows. The standard interfaces the introspection lists have none: GetAll on them is
    ///     empty, as sd-bus answers (gdbus introspect asks for each).
    /// </summary>
    private IReadOnlyList<DBusProperty>? PropertiesOf(string interfaceName)
    {
        return interfaceName.Length == 0 || interfaceName == Interface ? Properties()
            : interfaceName is StandardNames.Properties or StandardNames.Introspectable or StandardNames.Peer ? []
            : null;
    }

    private DBusConnection Connected()
    {
        return _connection ?? throw new InvalidOperationException("Not on the session bus yet");
    }
}