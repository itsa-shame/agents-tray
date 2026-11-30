namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>A structure, "(…)", or a dictionary entry, "{…}": its fields in order.</summary>
internal sealed record DBusStructValue(string Signature, IReadOnlyList<DBusValue> Fields) : DBusValue(Signature);