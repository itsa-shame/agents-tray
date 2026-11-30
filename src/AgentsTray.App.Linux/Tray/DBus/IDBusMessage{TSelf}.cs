namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     A message body that also reads itself. Every message has both directions; the one this app never takes (it never
///     calls GetLayout, so it never encodes that request) throws <see cref="NotImplementedException" />.
/// </summary>
internal interface IDBusMessage<TSelf> : IDBusMessage
    where TSelf : IDBusMessage<TSelf>
{
    /// <summary>Reads the body's values in order; a body of other types is <see cref="InvalidDataException" />.</summary>
    static abstract TSelf Decode(IDBusReader reader);
}