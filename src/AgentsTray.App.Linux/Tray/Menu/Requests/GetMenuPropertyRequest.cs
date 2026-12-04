using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>GetProperty(id, name): one property of one item. Not supported: panels read items through GetLayout.</summary>
internal sealed record GetMenuPropertyRequest(int Id, string Name) : IDBusRequest<GetMenuPropertyRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "GetProperty";

    public static GetMenuPropertyRequest Decode(IDBusReader reader)
    {
        return new GetMenuPropertyRequest(reader.ReadInt32(), reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}