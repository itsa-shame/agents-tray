namespace AgentsTray.App.Linux.Tray.DBus.Standard.Requests;

/// <summary>
///     org.freedesktop.DBus.Properties.Set(interface, property, value); every property here is read-only, so the
///     value is skipped.
/// </summary>
internal sealed record SetPropertyRequest(string InterfaceName, string PropertyName) : IDBusRequest<SetPropertyRequest>
{
    public static string Interface => StandardNames.Properties;

    public static string Member => "Set";

    public static SetPropertyRequest Decode(IDBusReader reader)
    {
        var request = new SetPropertyRequest(reader.ReadString(), reader.ReadString());
        reader.Skip();
        return request;
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}