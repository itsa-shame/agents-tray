namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>A variant, "v": one value that carries its own signature.</summary>
internal sealed record DBusVariantValue(DBusValue Value) : DBusValue("v");