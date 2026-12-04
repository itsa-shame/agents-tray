using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>The answer to EventGroup: the ids that were not found.</summary>
internal sealed record EventGroupResponse(IReadOnlyList<int> IdErrors) : IDBusMessage<EventGroupResponse>
{
    public static EventGroupResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(IdErrors);
    }
}