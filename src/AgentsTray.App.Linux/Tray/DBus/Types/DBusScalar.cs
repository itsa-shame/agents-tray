namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>
///     A basic value: bool, an integer, a double, a string, an object path (<see cref="DBusObjectPath" />) or a
///     signature.
/// </summary>
internal sealed record DBusScalar(string Signature, object Value) : DBusValue(Signature);