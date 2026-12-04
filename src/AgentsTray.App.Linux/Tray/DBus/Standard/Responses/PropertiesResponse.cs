using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.DBus.Standard.Responses;

/// <summary>The answer to GetAll: name → value, a{sv}.</summary>
internal sealed record PropertiesResponse(IReadOnlyList<DBusProperty> Properties) : IDBusMessage<PropertiesResponse>
{
    public static PropertiesResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Properties);
    }
}