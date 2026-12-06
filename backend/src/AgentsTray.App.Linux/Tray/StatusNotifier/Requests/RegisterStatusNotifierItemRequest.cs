using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>Registers the item, by its service name, with the panel's StatusNotifierWatcher.</summary>
internal sealed record RegisterStatusNotifierItemRequest(string Service)
    : IDBusMessage<RegisterStatusNotifierItemRequest>, IDBusCall<EmptyResponse>
{
    public const string WatcherName = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";

    public DBusTarget Target => new(WatcherName, WatcherPath, WatcherName, "RegisterStatusNotifierItem");

    public static RegisterStatusNotifierItemRequest Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Service);
    }
}