using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.Domain;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>AboutToShowGroup(ids): AboutToShow for several items.</summary>
internal sealed record AboutToShowGroupRequest(IReadOnlyList<int> Ids) : IDBusRequest<AboutToShowGroupRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "AboutToShowGroup";

    public static AboutToShowGroupRequest Decode(IDBusReader reader)
    {
        return new AboutToShowGroupRequest(reader.ReadInt32Array());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}