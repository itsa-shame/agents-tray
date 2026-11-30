using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tests.Tray.DBus;

public class DBusBodyReaderTests
{
    [Fact]
    public void Reads_back_what_the_body_wrote()
    {
        var reader = Bodies.Reader(w => w
            .Write(true)
            .Write(-5)
            .Write(7u)
            .Write("text")
            .Write(new DBusObjectPath("/MenuBar"))
            .Write(new byte[] { 1, 2, 3 })
            .Write(new[] { 4, 5 })
            .Write(new[] { "a", "b" }));

        Assert.True(reader.ReadBool());
        Assert.Equal(-5, reader.ReadInt32());
        Assert.Equal(7u, reader.ReadUInt32());
        Assert.Equal("text", reader.ReadString());
        Assert.Equal(new DBusObjectPath("/MenuBar"), reader.ReadObjectPath());
        Assert.Equal(new byte[] { 1, 2, 3 }, reader.ReadBytes());
        Assert.Equal([4, 5], reader.ReadInt32Array());
        Assert.Equal(["a", "b"], reader.ReadStringArray());
    }

    [Fact]
    public void Reads_structs_and_arrays_of_structs()
    {
        var reader = Bodies.Reader(w => w.Write(new Pair(1, "a")).Write(new[] { new Pair(2, "b"), new Pair(3, "c") }));

        Assert.Equal(new Pair(1, "a"), reader.ReadStruct<Pair>());
        Assert.Equal([new Pair(2, "b"), new Pair(3, "c")], reader.ReadStructArray<Pair>());
    }

    [Fact]
    public void Skip_passes_over_a_value_of_any_type()
    {
        var reader = Bodies.Reader(w => w.Write((DBusVariant)"ignored").Write(new Pair(1, "a")).Write(9));

        reader.Skip();
        reader.Skip();

        Assert.Equal(9, reader.ReadInt32());
    }

    [Fact]
    public void A_value_of_another_type_is_invalid_data()
    {
        var reader = Bodies.Reader(w => w.Write(5));

        Assert.Throws<InvalidDataException>(() => reader.ReadString());
    }

    [Fact]
    public void Reading_past_the_end_is_invalid_data()
    {
        var reader = Bodies.Reader(w => w.Write(5));
        reader.ReadInt32();

        Assert.Throws<InvalidDataException>(() => reader.ReadInt32());
        Assert.Throws<InvalidDataException>(() => reader.Skip());
    }

    [Fact]
    public void A_struct_of_another_signature_is_invalid_data()
    {
        var reader = Bodies.Reader(w => w.Write(new Pair(1, "a")));

        Assert.Throws<InvalidDataException>(() => reader.ReadStruct<Single>());
    }

    [Fact]
    public void An_array_of_another_element_type_is_invalid_data()
    {
        var reader = Bodies.Reader(w => w.Write(new[] { "a" }));

        Assert.Throws<InvalidDataException>(() => reader.ReadInt32Array());
    }

    private sealed record Pair(int Number, string Text) : IDBusStruct<Pair>
    {
        public static string Signature => "(is)";

        public static Pair Decode(IDBusReader reader)
        {
            return new Pair(reader.ReadInt32(), reader.ReadString());
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Number).Write(Text);
        }
    }

    private sealed record Single(int Number) : IDBusStruct<Single>
    {
        public static string Signature => "(i)";

        public static Single Decode(IDBusReader reader)
        {
            return new Single(reader.ReadInt32());
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Number);
        }
    }
}