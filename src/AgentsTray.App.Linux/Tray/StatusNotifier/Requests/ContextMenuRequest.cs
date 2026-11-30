using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>ContextMenu(x, y): a host without dbusmenu asks the item to show its own menu.</summary>
internal sealed record ContextMenuRequest(int X, int Y) : IDBusRequest<ContextMenuRequest>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "ContextMenu";

    public static ContextMenuRequest Decode(IDBusReader reader)
    {
        return new ContextMenuRequest(reader.ReadInt32(), reader.ReadInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}