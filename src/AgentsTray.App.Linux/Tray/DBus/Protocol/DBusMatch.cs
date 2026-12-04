using AgentsTray.App.Linux.Tray.DBus.Standard;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>
///     Which signals to receive besides their interface and member: from whom, from which object, with which first
///     argument.
/// </summary>
internal sealed record DBusMatch(string? Sender, string? Path, string? Arg0)
{
    /// <summary>Signals of the bus daemon (NameOwnerChanged), optionally about one name.</summary>
    public static DBusMatch FromBus(string? arg0 = null)
    {
        return new DBusMatch(StandardNames.Bus, StandardNames.BusPath, arg0);
    }
}