using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>A method call this app makes (DBusDispatcher.CallAsync): where it goes and what answers it.</summary>
internal interface IDBusCall<TResponse> : IDBusMessage
    where TResponse : IDBusMessage<TResponse>
{
    DBusTarget Target { get; }
}