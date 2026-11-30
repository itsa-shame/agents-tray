using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>Scroll(delta, orientation): the wheel over the icon; accepted and ignored.</summary>
internal sealed record ScrollRequest(int Delta, string Orientation) : IDBusRequest<ScrollRequest>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "Scroll";

    public static ScrollRequest Decode(IDBusReader reader)
    {
        return new ScrollRequest(reader.ReadInt32(), reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}