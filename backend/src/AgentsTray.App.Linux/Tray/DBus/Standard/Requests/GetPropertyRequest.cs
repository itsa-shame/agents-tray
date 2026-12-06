namespace AgentsTray.App.Linux.Tray.DBus.Standard.Requests;

/// <summary>org.freedesktop.DBus.Properties.Get(interface, property).</summary>
internal sealed record GetPropertyRequest(string InterfaceName, string PropertyName) : IDBusRequest<GetPropertyRequest>
{
    public static string Interface => StandardNames.Properties;

    public static string Member => "Get";

    public static GetPropertyRequest Decode(IDBusReader reader)
    {
        return new GetPropertyRequest(reader.ReadString(), reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}