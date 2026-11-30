namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     A method call to one of this app's objects: <see cref="DBusDispatcher" /> finds its handler by interface and
///     member.
/// </summary>
internal interface IDBusRequest<TSelf> : IDBusMessage<TSelf>
    where TSelf : IDBusRequest<TSelf>
{
    static abstract string Interface { get; }

    static abstract string Member { get; }
}