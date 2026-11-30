using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>Event(id, eventId, data, timestamp): "clicked", "hovered", "opened" and so on; the data is skipped.</summary>
internal sealed record MenuEventRequest(int Id, string EventId, uint Timestamp) : IDBusRequest<MenuEventRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "Event";

    public static MenuEventRequest Decode(IDBusReader reader)
    {
        var id = reader.ReadInt32();
        var eventId = reader.ReadString();
        reader.Skip();
        return new MenuEventRequest(id, eventId, reader.ReadUInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}