namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>A byte array, "ay", kept whole (an icon's pixels) rather than one value per byte.</summary>
internal sealed record DBusBytes(byte[] Value) : DBusValue("ay");