using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>
///     Writes a message body value by value. The overload picks the D-Bus type, and the signature builds up as the values
///     go in (comment: the type each one adds), so a message never spells out "u(ia{sv}av)" itself.
/// </summary>
internal interface IDBusWriter
{
    IDBusWriter Write(bool value); // b

    IDBusWriter Write(int value); // i

    IDBusWriter Write(uint value); // u

    IDBusWriter Write(string value); // s

    IDBusWriter Write(DBusObjectPath value); // o

    IDBusWriter Write(byte[] value); // ay

    IDBusWriter Write(IReadOnlyList<int> values); // ai

    IDBusWriter Write(IReadOnlyList<string> values); // as

    IDBusWriter Write(IReadOnlyList<DBusProperty> properties); // a{sv}

    IDBusWriter Write(DBusVariant value); // v

    IDBusWriter Write(IReadOnlyList<DBusVariant> values); // av

    IDBusWriter Write<T>(T value) // (…)
        where T : IDBusStruct<T>;

    IDBusWriter Write<T>(IReadOnlyList<T> values) // a(…)
        where T : IDBusStruct<T>;
}