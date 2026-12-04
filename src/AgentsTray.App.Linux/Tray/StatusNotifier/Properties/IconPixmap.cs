using AgentsTray.App.Linux.Tray.DBus;

namespace AgentsTray.App.Linux.Tray.StatusNotifier.Properties;

/// <summary>One size of the icon, (iiay): width, height, ARGB32 pixels in network byte order.</summary>
internal sealed record IconPixmap(int Width, int Height, byte[] Argb) : IDBusStruct<IconPixmap>
{
    public static string Signature => "(iiay)";

    public static IconPixmap Decode(IDBusReader reader)
    {
        throw new NotImplementedException();
    }

    public void Encode(IDBusWriter writer)
    {
        writer.Write(Width).Write(Height).Write(Argb);
    }
}