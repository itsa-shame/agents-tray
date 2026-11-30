using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>The answer to GetGroupProperties: the asked items the layout still has.</summary>
internal sealed record GroupPropertiesResponse(IReadOnlyList<MenuItemProperties> Items)
    : IDBusMessage<GroupPropertiesResponse>
{
    public static GroupPropertiesResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Items);
    }
}