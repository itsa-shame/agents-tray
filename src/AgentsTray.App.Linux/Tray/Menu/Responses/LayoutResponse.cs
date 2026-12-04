using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Responses;

/// <summary>The answer to GetLayout: the layout's revision and the subtree.</summary>
internal sealed record LayoutResponse(uint Revision, MenuNode Root) : IDBusMessage<LayoutResponse>
{
    public static LayoutResponse Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Revision).Write(Root);
    }
}