namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>One method of an exported object, as <see cref="DBusDispatcher" /> keeps it: it answers a call's body.</summary>
internal interface IDBusCommand
{
    ValueTask<IDBusMessage> HandleAsync(IDBusReader body);
}
