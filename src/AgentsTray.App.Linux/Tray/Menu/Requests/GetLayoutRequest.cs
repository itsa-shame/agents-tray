using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>GetLayout(parentId, recursionDepth, propertyNames): the subtree under an item.</summary>
internal sealed record GetLayoutRequest(int ParentId, int RecursionDepth, IReadOnlyList<string> PropertyNames)
    : IDBusRequest<GetLayoutRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "GetLayout";

    public static GetLayoutRequest Decode(IDBusReader reader)
    {
        return new GetLayoutRequest(reader.ReadInt32(), reader.ReadInt32(), reader.ReadStringArray());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}