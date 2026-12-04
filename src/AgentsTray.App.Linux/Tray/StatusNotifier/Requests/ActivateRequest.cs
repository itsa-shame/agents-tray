using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>Activate(x, y): a click on the icon, with where it was ((0, 0) when the panel does not say).</summary>
internal sealed record ActivateRequest(int X, int Y) : IDBusRequest<ActivateRequest>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "Activate";

    public static ActivateRequest Decode(IDBusReader reader)
    {
        return new ActivateRequest(reader.ReadInt32(), reader.ReadInt32());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}