using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.Menu.Signals;

/// <summary>LayoutUpdated(revision, parent): the layout under parent changed, and the panel fetches it again.</summary>
internal sealed record LayoutUpdatedSignal(uint Revision, int Parent) : IDBusSignal<LayoutUpdatedSignal>
{
    public static string Interface => DBusMenu.InterfaceName;

    public static string Member => "LayoutUpdated";

    public static LayoutUpdatedSignal Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Revision).Write(Parent);
    }
}