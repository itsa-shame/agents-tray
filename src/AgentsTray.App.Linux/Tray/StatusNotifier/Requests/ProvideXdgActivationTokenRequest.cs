using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Requests;

/// <summary>ProvideXdgActivationToken(token): sent before Activate on Wayland, so the card may take the focus.</summary>
internal sealed record ProvideXdgActivationTokenRequest(string Token) : IDBusRequest<ProvideXdgActivationTokenRequest>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "ProvideXdgActivationToken";

    public static ProvideXdgActivationTokenRequest Decode(IDBusReader reader)
    {
        return new ProvideXdgActivationTokenRequest(reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}