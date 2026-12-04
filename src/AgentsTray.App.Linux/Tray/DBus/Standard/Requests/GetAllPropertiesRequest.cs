namespace AgentsTray.App.Linux.Tray.DBus.Standard.Requests;

/// <summary>org.freedesktop.DBus.Properties.GetAll(interface).</summary>
internal sealed record GetAllPropertiesRequest(string InterfaceName) : IDBusRequest<GetAllPropertiesRequest>
{
    public static string Interface => StandardNames.Properties;

    public static string Member => "GetAll";

    public static GetAllPropertiesRequest Decode(IDBusReader reader)
    {
        return new GetAllPropertiesRequest(reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}