namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>An array, "a…"; a dictionary, "a{…}", is an array of dictionary entries (<see cref="DBusStructValue" />).</summary>
internal sealed record DBusArray(string Signature, IReadOnlyList<DBusValue> Items) : DBusValue(Signature)
{
    /// <summary>The element type: everything after the "a".</summary>
    public string ElementSignature => Signature[1..];
}