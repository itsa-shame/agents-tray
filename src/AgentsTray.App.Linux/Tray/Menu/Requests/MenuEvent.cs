using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>One event of EventGroup, (isvu): id, event id, data (skipped), timestamp.</summary>
internal sealed record MenuEvent(int Id, string EventId, uint Timestamp) : IDBusStruct<MenuEvent>
{
    public static string Signature => "(isvu)";

    public static MenuEvent Decode(IDBusReader reader)
    {
        var id = reader.ReadInt32();
        var eventId = reader.ReadString();
        reader.Skip();
        return new MenuEvent(id, eventId, reader.ReadUInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}