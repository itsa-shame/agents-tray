using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tests;

/// <summary>Message bodies for the tests: what a message encodes, and readers over hand-written bodies.</summary>
internal static class Bodies
{
    public static DBusBody Encode(IDBusMessage message)
    {
        var body = new DBusBody();
        message.Encode(body);
        return body;
    }

    public static IDBusReader Reader(Action<IDBusWriter> write)
    {
        var body = new DBusBody();
        write(body);
        return new DBusBodyReader(body.Values);
    }

    public static IDBusReader Empty()
    {
        return new DBusBodyReader([]);
    }

    /// <summary>The value inside a variant, as the body holds it.</summary>
    public static DBusValue Unwrap(DBusVariant variant)
    {
        var body = new DBusBody();
        body.Write(variant);
        return Assert.IsType<DBusVariantValue>(Assert.Single(body.Values)).Value;
    }

    public static object Scalar(DBusVariant variant)
    {
        return Assert.IsType<DBusScalar>(Unwrap(variant)).Value;
    }

    public static object Scalar(DBusValue value)
    {
        return Assert.IsType<DBusScalar>(value).Value;
    }
}