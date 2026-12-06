using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>The answer to AboutToShowGroup: the items to fetch again, and the ids that were not found.</summary>
internal sealed record AboutToShowGroupResponse(IReadOnlyList<int> UpdatesNeeded, IReadOnlyList<int> IdErrors)
    : IDBusMessage<AboutToShowGroupResponse>
{
    public static AboutToShowGroupResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(UpdatesNeeded).Write(IdErrors);
    }
}