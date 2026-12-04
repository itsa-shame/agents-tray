using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Signals;

/// <summary>NewIcon: the panel reads IconPixmap and IconAccessibleDesc again.</summary>
internal sealed record NewIconSignal : IDBusSignal<NewIconSignal>
{
    public static string Interface => StatusNotifierItem.InterfaceName;

    public static string Member => "NewIcon";

    public static NewIconSignal Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
    }
}