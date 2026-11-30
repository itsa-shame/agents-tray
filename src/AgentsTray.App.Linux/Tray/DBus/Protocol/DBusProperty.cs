using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>A named read-only property and its value: an entry of the a{sv} dictionary that GetAll answers.</summary>
internal sealed record DBusProperty(string Name, DBusVariant Value);