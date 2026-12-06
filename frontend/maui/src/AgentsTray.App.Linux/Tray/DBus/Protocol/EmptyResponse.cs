namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>A method return without a body: the answer to Event, Activate, RegisterStatusNotifierItem and the like.</summary>
internal sealed record EmptyResponse : IDBusMessage<EmptyResponse>
{
    private EmptyResponse()
    {
    }

    public static EmptyResponse Instance { get; } = new();

    public static EmptyResponse Decode(IDBusReader reader)
    {
        return Instance;
    }

    public void Encode(IDBusWriter writer)
    {
    }
}