namespace AgentsTray.App.Linux.Tray.DBus.Standard.Responses;

/// <summary>The bus daemon's answer to NameHasOwner.</summary>
internal sealed record NameHasOwnerResponse(bool HasOwner) : IDBusMessage<NameHasOwnerResponse>
{
    public static NameHasOwnerResponse Decode(IDBusReader reader)
    {
        return new NameHasOwnerResponse(reader.ReadBool());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}