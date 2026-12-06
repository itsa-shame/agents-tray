namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>
///     One value of a message body with its complete D-Bus type: <see cref="Protocol.DBusBody" /> builds these,
///     <see cref="Protocol.DBusWire" />
///     turns them into bytes and back, <see cref="Protocol.DBusBodyReader" /> walks them.
/// </summary>
internal abstract record DBusValue(string Signature);