using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>AboutToShow(id): the panel is about to show an item's children.</summary>
internal sealed record AboutToShowRequest(int Id) : IDBusRequest<AboutToShowRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "AboutToShow";

    public static AboutToShowRequest Decode(IDBusReader reader)
    {
        return new AboutToShowRequest(reader.ReadInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}