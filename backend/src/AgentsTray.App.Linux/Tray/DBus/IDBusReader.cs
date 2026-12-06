using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     Reads a message body value by value, in order. A value of another type than asked, or none left, is
///     <see cref="InvalidDataException" />: the caller sent a body that does not match the method.
/// </summary>
internal interface IDBusReader
{
    bool ReadBool();

    int ReadInt32();

    uint ReadUInt32();

    string ReadString();

    DBusObjectPath ReadObjectPath();

    byte[] ReadBytes();

    IReadOnlyList<int> ReadInt32Array();

    IReadOnlyList<string> ReadStringArray();

    T ReadStruct<T>()
        where T : IDBusStruct<T>;

    IReadOnlyList<T> ReadStructArray<T>()
        where T : IDBusStruct<T>;

    /// <summary>Passes over the next value, whatever its type (an event's data, the value Set brings).</summary>
    void Skip();
}