namespace AgentsTray.App.Linux.Tray.DBus.Standard;

/// <summary>Names from the D-Bus specification: the standard interfaces every object has, and the bus itself.</summary>
internal static class StandardNames
{
    public const string Properties = "org.freedesktop.DBus.Properties";
    public const string Introspectable = "org.freedesktop.DBus.Introspectable";
    public const string Peer = "org.freedesktop.DBus.Peer";

    /// <summary>The bus daemon's name and interface.</summary>
    public const string Bus = "org.freedesktop.DBus";

    public const string BusPath = "/org/freedesktop/DBus";
}