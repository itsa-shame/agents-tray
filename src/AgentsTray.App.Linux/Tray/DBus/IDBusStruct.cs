namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     A structure inside a body. It declares its signature, "(…)", because an empty array of it still has to name its
///     element type; <see cref="Protocol.DBusBody" /> checks that what it writes matches.
/// </summary>
internal interface IDBusStruct<TSelf> : IDBusMessage<TSelf>
    where TSelf : IDBusStruct<TSelf>
{
    static abstract string Signature { get; }
}