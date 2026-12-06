using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Requests;

/// <summary>EventGroup(events): several events at once.</summary>
internal sealed record MenuEventGroupRequest(IReadOnlyList<MenuEvent> Events) : IDBusRequest<MenuEventGroupRequest>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "EventGroup";

    public static MenuEventGroupRequest Decode(IDBusReader reader)
    {
        return new MenuEventGroupRequest(reader.ReadStructArray<MenuEvent>());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}