using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.Domain;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>GetGroupProperties(ids, propertyNames): the properties of several items.</summary>
internal sealed record GetGroupPropertiesRequest(IReadOnlyList<int> Ids, IReadOnlyList<string> PropertyNames)
    : IDBusRequest<GetGroupPropertiesRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "GetGroupProperties";

    public static GetGroupPropertiesRequest Decode(IDBusReader reader)
    {
        return new GetGroupPropertiesRequest(reader.ReadInt32Array(), reader.ReadStringArray());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}