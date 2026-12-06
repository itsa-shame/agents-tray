using AgentsTray.App.Linux.Tray.DBus.Types;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>
///     Body values to Tmds' message bytes and back, by their signatures. Besides the dispatcher this is the only place
///     that
///     touches <see cref="MessageWriter" /> and <see cref="Reader" />. Both are mutable ref structs and always travel by
///     reference: a copy would leave the original's position behind, the next value would overwrite the copy's bytes, and
///     the bus would disconnect a sender whose body no longer matches its signature.
/// </summary>
internal static class DBusWire
{
    public static void Write(ref MessageWriter writer, IReadOnlyList<DBusValue> values)
    {
        foreach (var value in values) Write(ref writer, value);
    }

    /// <summary>The body of a received message, read by the signature in its header.</summary>
    public static IReadOnlyList<DBusValue> Read(Message message)
    {
        var reader = message.GetBodyReader();
        var values = new List<DBusValue>();
        foreach (var type in DBusSignature.Split(message.SignatureIsSet ? message.SignatureAsString : ""))
            values.Add(Read(ref reader, type));

        return values;
    }

    private static void Write(ref MessageWriter writer, DBusValue value)
    {
        switch (value)
        {
            case DBusScalar scalar:
                WriteScalar(ref writer, scalar);
                break;
            case DBusBytes bytes:
                writer.WriteArray(bytes.Value);
                break;
            case DBusArray { ElementSignature: ['{', ..] } dictionary:
                WriteDictionary(ref writer, dictionary);
                break;
            case DBusArray array:
                WriteArray(ref writer, array);
                break;
            case DBusStructValue structure:
                writer.WriteStructureStart();
                Write(ref writer, structure.Fields);
                break;
            case DBusVariantValue variant:
                writer.WriteSignature(variant.Value.Signature);
                Write(ref writer, variant.Value);
                break;
            default:
                throw new InvalidOperationException($"No way to write {value.GetType().Name}");
        }
    }

    private static void WriteArray(ref MessageWriter writer, DBusArray array)
    {
        var start = writer.WriteArrayStart(TypeOf(array.ElementSignature[0]));
        foreach (var item in array.Items) Write(ref writer, item);

        writer.WriteArrayEnd(start);
    }

    private static void WriteDictionary(ref MessageWriter writer, DBusArray dictionary)
    {
        var start = writer.WriteDictionaryStart();
        foreach (var entry in dictionary.Items.Cast<DBusStructValue>())
        {
            writer.WriteDictionaryEntryStart();
            Write(ref writer, entry.Fields);
        }

        writer.WriteDictionaryEnd(start);
    }

    private static void WriteScalar(ref MessageWriter writer, DBusScalar scalar)
    {
        switch (scalar.Signature)
        {
            case "b": writer.WriteBool((bool)scalar.Value); break;
            case "y": writer.WriteByte((byte)scalar.Value); break;
            case "n": writer.WriteInt16((short)scalar.Value); break;
            case "q": writer.WriteUInt16((ushort)scalar.Value); break;
            case "i": writer.WriteInt32((int)scalar.Value); break;
            case "u": writer.WriteUInt32((uint)scalar.Value); break;
            case "x": writer.WriteInt64((long)scalar.Value); break;
            case "t": writer.WriteUInt64((ulong)scalar.Value); break;
            case "d": writer.WriteDouble((double)scalar.Value); break;
            case "s": writer.WriteString((string)scalar.Value); break;
            case "o": writer.WriteObjectPath(((DBusObjectPath)scalar.Value).Value); break;
            case "g": writer.WriteSignature((string)scalar.Value); break;
            default: throw new InvalidOperationException($"No way to write a \"{scalar.Signature}\" value");
        }
    }

    private static DBusValue Read(ref Reader reader, string type)
    {
        return type switch
        {
            "v" => new DBusVariantValue(Read(ref reader, Single(reader.ReadSignatureAsString()))),
            ['(', ..] => ReadStruct(ref reader, type),
            "ay" => new DBusBytes(reader.ReadArrayOfByte()),
            ['a', '{', ..] => ReadDictionary(ref reader, type),
            ['a', ..] => ReadArray(ref reader, type),
            _ => new DBusScalar(type, ReadScalar(ref reader, type))
        };
    }

    private static DBusStructValue ReadStruct(ref Reader reader, string type)
    {
        reader.AlignStruct();
        return new DBusStructValue(type, ReadFields(ref reader, type[1..^1]));
    }

    private static DBusArray ReadArray(ref Reader reader, string type)
    {
        var element = type[1..];
        var items = new List<DBusValue>();
        var end = reader.ReadArrayStart(TypeOf(element[0]));
        while (reader.HasNext(end)) items.Add(Read(ref reader, element));

        return new DBusArray(type, items);
    }

    private static DBusArray ReadDictionary(ref Reader reader, string type)
    {
        var entry = type[1..];
        var items = new List<DBusValue>();
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(new DBusStructValue(entry, ReadFields(ref reader, entry[1..^1])));
        }

        return new DBusArray(type, items);
    }

    private static List<DBusValue> ReadFields(ref Reader reader, string fieldTypes)
    {
        var fields = new List<DBusValue>();
        foreach (var field in DBusSignature.Split(fieldTypes)) fields.Add(Read(ref reader, field));

        return fields;
    }

    private static object ReadScalar(ref Reader reader, string type)
    {
        return type switch
        {
            "b" => reader.ReadBool(),
            "y" => reader.ReadByte(),
            "n" => reader.ReadInt16(),
            "q" => reader.ReadUInt16(),
            "i" => reader.ReadInt32(),
            "u" => reader.ReadUInt32(),
            "x" => reader.ReadInt64(),
            "t" => reader.ReadUInt64(),
            "d" => reader.ReadDouble(),
            "s" => reader.ReadString(),
            "o" => new DBusObjectPath(reader.ReadObjectPathAsString()),
            "g" => reader.ReadSignatureAsString(),
            _ => throw new InvalidDataException($"No way to read a \"{type}\" value")
        };
    }

    /// <summary>A variant's signature: exactly one complete type.</summary>
    private static string Single(string signature)
    {
        return DBusSignature.Split(signature) is [var type]
            ? type
            : throw new InvalidDataException($"A variant of \"{signature}\"");
    }

    private static DBusType TypeOf(char code)
    {
        return code switch
        {
            'b' => DBusType.Bool,
            'y' => DBusType.Byte,
            'n' => DBusType.Int16,
            'q' => DBusType.UInt16,
            'i' => DBusType.Int32,
            'u' => DBusType.UInt32,
            'x' => DBusType.Int64,
            't' => DBusType.UInt64,
            'd' => DBusType.Double,
            's' => DBusType.String,
            'o' => DBusType.ObjectPath,
            'g' => DBusType.Signature,
            'v' => DBusType.Variant,
            'a' => DBusType.Array,
            '(' => DBusType.Struct,
            '{' => DBusType.DictEntry,
            _ => throw new InvalidDataException($"No D-Bus type '{code}'")
        };
    }
}