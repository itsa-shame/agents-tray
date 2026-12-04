using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>One item of the answer to GetGroupProperties, (ia{sv}).</summary>
internal sealed record MenuItemProperties(int Id, IReadOnlyList<DBusProperty> Properties)
    : IDBusStruct<MenuItemProperties>
{
    public static string Signature => "(ia{sv})";

    public static MenuItemProperties Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Id).Write(Properties);
    }
}