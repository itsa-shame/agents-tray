using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus.Standard.Responses;

/// <summary>The answer to Get: the value, as a variant.</summary>
internal sealed record PropertyResponse(DBusVariant Value) : IDBusMessage<PropertyResponse>
{
    public static PropertyResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Value);
    }
}