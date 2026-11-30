using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>SecondaryActivate(x, y): a middle click; handled like Activate.</summary>
internal sealed record SecondaryActivateRequest(int X, int Y) : IDBusRequest<SecondaryActivateRequest>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "SecondaryActivate";

    public static SecondaryActivateRequest Decode(IDBusReader reader)
    {
        return new SecondaryActivateRequest(reader.ReadInt32(), reader.ReadInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}