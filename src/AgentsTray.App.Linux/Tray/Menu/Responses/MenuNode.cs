using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>One item of a layout, (ia{sv}av): id, properties, then each child as a variant of the same structure.</summary>
internal sealed record MenuNode(int Id, IReadOnlyList<DBusProperty> Properties, IReadOnlyList<MenuNode> Children)
    : IDBusStruct<MenuNode>
{
    public static string Signature => "(ia{sv}av)";

    public static MenuNode Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Id).Write(Properties).Write(Children.Select(child => DBusVariant.Of(child)).ToArray());
    }
}