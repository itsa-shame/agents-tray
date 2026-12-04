using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;

namespace AgentsTray.App.Linux.Tray.DBus.Standard.Requests;

/// <summary>Asks the bus daemon whether a name has an owner (is a StatusNotifierWatcher running?).</summary>
internal sealed record NameHasOwnerRequest(string Name)
    : IDBusMessage<NameHasOwnerRequest>, IDBusCall<NameHasOwnerResponse>
{
    public DBusTarget Target => DBusTarget.Bus("NameHasOwner");

    public static NameHasOwnerRequest Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Name);
    }
}