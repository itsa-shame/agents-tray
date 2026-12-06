namespace AgentsTray.App.Linux.Tray.DBus.Types;

/// <summary>
///     A variant, "v" (a property's value), that writes its one value itself; its signature is whatever that value writes.
///     Basic values convert implicitly (<c>new DBusProperty("Version", 3u)</c>); arrays and structures go through
///     <see cref="From" /> and <see cref="Of{T}(T)" />.
/// </summary>
internal sealed class DBusVariant(Action<IDBusWriter> encode)
{
    public static implicit operator DBusVariant(bool value)
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    public static implicit operator DBusVariant(int value)
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    public static implicit operator DBusVariant(uint value)
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    public static implicit operator DBusVariant(string value)
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    public static implicit operator DBusVariant(DBusObjectPath value)
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    /// <summary>
    ///     "as". Not an implicit conversion: an array would then fit both Write(IReadOnlyList&lt;string&gt;) and
    ///     Write(DBusVariant).
    /// </summary>
    public static DBusVariant From(IReadOnlyList<string> values)
    {
        return new DBusVariant(writer => writer.Write(values));
    }

    public static DBusVariant Of<T>(T value)
        where T : IDBusStruct<T>
    {
        return new DBusVariant(writer => writer.Write(value));
    }

    public static DBusVariant Of<T>(IReadOnlyList<T> values)
        where T : IDBusStruct<T>
    {
        return new DBusVariant(writer => writer.Write(values));
    }

    /// <summary>Writes the value alone, without the variant's signature: the writer adds that.</summary>
    public void Encode(IDBusWriter writer)
    {
        encode(writer);
    }
}