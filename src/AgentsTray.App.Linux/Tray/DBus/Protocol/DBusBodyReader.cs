using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>The reader: walks a body's values in order, each checked against the type asked for.</summary>
internal sealed class DBusBodyReader(IReadOnlyList<DBusValue> values) : IDBusReader
{
    private int _next;

    public bool ReadBool()
    {
        return (bool)Scalar("b");
    }

    public int ReadInt32()
    {
        return (int)Scalar("i");
    }

    public uint ReadUInt32()
    {
        return (uint)Scalar("u");
    }

    public string ReadString()
    {
        return (string)Scalar("s");
    }

    public DBusObjectPath ReadObjectPath()
    {
        return (DBusObjectPath)Scalar("o");
    }

    public byte[] ReadBytes()
    {
        return Next<DBusBytes>("ay").Value;
    }

    public IReadOnlyList<int> ReadInt32Array()
    {
        return [.. Next<DBusArray>("ai").Items.Select(item => (int)((DBusScalar)item).Value)];
    }

    public IReadOnlyList<string> ReadStringArray()
    {
        return [.. Next<DBusArray>("as").Items.Select(item => (string)((DBusScalar)item).Value)];
    }

    public T ReadStruct<T>()
        where T : IDBusStruct<T>
    {
        return Decode<T>(Next<DBusStructValue>(T.Signature));
    }

    public IReadOnlyList<T> ReadStructArray<T>()
        where T : IDBusStruct<T>
    {
        return [.. Next<DBusArray>("a" + T.Signature).Items.Select(item => Decode<T>((DBusStructValue)item))];
    }

    public void Skip()
    {
        Take();
    }

    private static T Decode<T>(DBusStructValue value)
        where T : IDBusStruct<T>
    {
        return T.Decode(new DBusBodyReader(value.Fields));
    }

    private object Scalar(string signature)
    {
        return Next<DBusScalar>(signature).Value;
    }

    private TValue Next<TValue>(string signature)
        where TValue : DBusValue
    {
        var value = Take();
        return value is TValue typed && value.Signature == signature
            ? typed
            : throw new InvalidDataException($"Expected {signature}, found {value.Signature}");
    }

    private DBusValue Take()
    {
        return _next < values.Count ? values[_next++] : throw new InvalidDataException("The body has no more values");
    }
}