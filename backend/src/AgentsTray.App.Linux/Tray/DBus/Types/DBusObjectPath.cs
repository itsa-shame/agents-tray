namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>An object path, "o" (/MenuBar): a string the bus checks as a path, kept apart from "s".</summary>
internal readonly record struct DBusObjectPath(string Value);