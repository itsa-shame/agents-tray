using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>
///     The writer: collects a body's values (<see cref="DBusValue" />) and their signature as they come in. The dispatcher
///     puts the signature into the message header and the values through <see cref="DBusWire" />; the tests read them back
///     with <see cref="DBusBodyReader" />.
/// </summary>
internal sealed class DBusBody : IDBusWriter
{
    private readonly List<DBusValue> _values = [];

    public IReadOnlyList<DBusValue> Values => _values;

    public string Signature => string.Concat(_values.Select(value => value.Signature));

    public IDBusWriter Write(bool value)
    {
        return Add(new DBusScalar("b", value));
    }

    public IDBusWriter Write(int value)
    {
        return Add(new DBusScalar("i", value));
    }

    public IDBusWriter Write(uint value)
    {
        return Add(new DBusScalar("u", value));
    }

    public IDBusWriter Write(string value)
    {
        return Add(new DBusScalar("s", value));
    }

    public IDBusWriter Write(DBusObjectPath value)
    {
        return Add(new DBusScalar("o", value));
    }

    public IDBusWriter Write(byte[] value)
    {
        return Add(new DBusBytes(value));
    }

    public IDBusWriter Write(IReadOnlyList<int> values)
    {
        return Add(new DBusArray("ai", [.. values.Select(value => new DBusScalar("i", value))]));
    }

    public IDBusWriter Write(IReadOnlyList<string> values)
    {
        return Add(new DBusArray("as", [.. values.Select(value => new DBusScalar("s", value))]));
    }

    public IDBusWriter Write(IReadOnlyList<DBusProperty> properties)
    {
        return Add(new DBusArray("a{sv}", [.. properties.Select(Entry)]));
    }

    public IDBusWriter Write(DBusVariant value)
    {
        return Add(Variant(value));
    }

    public IDBusWriter Write(IReadOnlyList<DBusVariant> values)
    {
        return Add(new DBusArray("av", [.. values.Select(Variant)]));
    }

    public IDBusWriter Write<T>(T value)
        where T : IDBusStruct<T>
    {
        return Add(Struct(value));
    }

    public IDBusWriter Write<T>(IReadOnlyList<T> values)
        where T : IDBusStruct<T>
    {
        return Add(new DBusArray("a" + T.Signature, [.. values.Select(value => Struct(value))]));
    }

    /// <summary>The body a message writes.</summary>
    public static DBusBody Of(IDBusMessage message)
    {
        var body = new DBusBody();
        message.Encode(body);
        return body;
    }

    /// <summary>A structure's fields, checked against the signature it declares: a mismatch is a bug in the structure.</summary>
    private static DBusStructValue Struct<T>(T value)
        where T : IDBusStruct<T>
    {
        var fields = Of(value);
        var signature = "(" + fields.Signature + ")";
        return signature == T.Signature
            ? new DBusStructValue(signature, fields.Values)
            : throw new InvalidOperationException($"{typeof(T).Name} declares {T.Signature} but writes {signature}");
    }

    private static DBusVariantValue Variant(DBusVariant variant)
    {
        var body = new DBusBody();
        variant.Encode(body);
        return body.Values.Count == 1
            ? new DBusVariantValue(body.Values[0])
            : throw new InvalidOperationException(
                $"A variant holds one value, not {body.Values.Count} ({body.Signature})");
    }

    private static DBusStructValue Entry(DBusProperty property)
    {
        return new DBusStructValue("{sv}", [new DBusScalar("s", property.Name), Variant(property.Value)]);
    }

    private DBusBody Add(DBusValue value)
    {
        _values.Add(value);
        return this;
    }
}