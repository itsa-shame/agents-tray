using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Properties;

/// <summary>The tooltip, (sa(iiay)ss): icon name, icon pixmaps, title, text.</summary>
internal sealed record ToolTip(string IconName, IReadOnlyList<IconPixmap> Icons, string Title, string Text)
    : IDBusStruct<ToolTip>
{
    public static string Signature => "(sa(iiay)ss)";

    public static ToolTip Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(IconName).Write(Icons).Write(Title).Write(Text);
    }
}