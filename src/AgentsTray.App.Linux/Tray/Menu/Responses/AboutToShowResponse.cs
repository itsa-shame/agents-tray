using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>The answer to AboutToShow: whether the panel should fetch the layout again.</summary>
internal sealed record AboutToShowResponse(bool NeedUpdate) : IDBusMessage<AboutToShowResponse>
{
    public static AboutToShowResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(NeedUpdate);
    }
}