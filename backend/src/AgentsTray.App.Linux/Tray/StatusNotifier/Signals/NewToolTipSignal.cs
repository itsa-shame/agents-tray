using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Signals;

/// <summary>NewToolTip: the panel reads ToolTip again.</summary>
internal sealed record NewToolTipSignal : IDBusSignal<NewToolTipSignal>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "NewToolTip";

    public static NewToolTipSignal Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
    }
}