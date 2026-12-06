namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>A D-Bus message body (a request, a response, a signal) or a structure inside one, which writes itself.</summary>
internal interface IDBusMessage
{
    /// <summary>Writes the body's values in order; the writer works out the signature.</summary>
    void Encode(IDBusWriter writer);
}