using AgentsTray.App.Linux.Tray.DBus.Standard;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>Where a call goes: the bus name, the object, the interface and the method.</summary>
internal readonly record struct DBusTarget(string Destination, string Path, string Interface, string Member)
{
    /// <summary>A method of the bus daemon (org.freedesktop.DBus at /org/freedesktop/DBus).</summary>
    public static DBusTarget Bus(string member)
    {
        return new DBusTarget(StandardNames.Bus, StandardNames.BusPath, StandardNames.Bus, member);
    }
}