using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tests.Tray.DBus;

public class DBusBodyTests
{
    [Fact]
    public void Basic_values_add_their_type_codes_to_the_signature()
    {
        var body = new DBusBody();
        body.Write(true).Write(-1).Write(2u).Write("text").Write(new DBusObjectPath("/a"));

        Assert.Equal("biuso", body.Signature);
        Assert.Equal<object>([true, -1, 2u, "text", new DBusObjectPath("/a")], body.Values.Select(Bodies.Scalar));
    }

    [Fact]
    public void An_empty_body_has_an_empty_signature()
    {
        var body = new DBusBody();

        Assert.Equal("", body.Signature);
        Assert.Empty(body.Values);
    }

    [Fact]
    public void Arrays_name_their_element_type_even_when_empty()
    {
        var body = new DBusBody();
        body.Write(Array.Empty<int>())
            .Write(Array.Empty<string>())
            .Write(Array.Empty<DBusProperty>())
            .Write(Array.Empty<DBusVariant>())
            .Write(Array.Empty<Pair>())
            .Write(new byte[] { 1, 2 });

        Assert.Equal("aiasa{sv}ava(is)ay", body.Signature);
        Assert.Equal(new byte[] { 1, 2 }, Assert.IsType<DBusBytes>(body.Values[5]).Value);
    }

    [Fact]
    public void Array_items_keep_their_order()
    {
        var body = new DBusBody();
        body.Write(new[] { 3, 1, 2 }).Write(new[] { "b", "a" });

        Assert.Equal<object>([3, 1, 2], Assert.IsType<DBusArray>(body.Values[0]).Items.Select(Bodies.Scalar));
        Assert.Equal<object>(["b", "a"], Assert.IsType<DBusArray>(body.Values[1]).Items.Select(Bodies.Scalar));
    }

    [Fact]
    public void A_struct_writes_its_fields_inside_parentheses()
    {
        var body = new DBusBody();
        body.Write(new Pair(7, "x"));

        Assert.Equal("(is)", body.Signature);
        var fields = Assert.IsType<DBusStructValue>(Assert.Single(body.Values)).Fields;
        Assert.Equal<object>([7, "x"], fields.Select(Bodies.Scalar));
    }

    [Fact]
    public void A_struct_that_writes_other_fields_than_it_declares_is_refused()
    {
        var body = new DBusBody();

        var error = Assert.Throws<InvalidOperationException>(() => body.Write(new HalfPair(7)));
        Assert.Contains("(is)", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_variant_carries_the_signature_of_its_value()
    {
        Assert.Equal("s", Bodies.Unwrap("x").Signature);
        Assert.Equal("i", Bodies.Unwrap(5).Signature);
        Assert.Equal("u", Bodies.Unwrap(5u).Signature);
        Assert.Equal("b", Bodies.Unwrap(true).Signature);
        Assert.Equal("o", Bodies.Unwrap(new DBusObjectPath("/a")).Signature);
        Assert.Equal("as", Bodies.Unwrap(DBusVariant.From(Array.Empty<string>())).Signature);
        Assert.Equal("(is)", Bodies.Unwrap(DBusVariant.Of(new Pair(1, "a"))).Signature);
        Assert.Equal("a(is)", Bodies.Unwrap(DBusVariant.Of<Pair>([])).Signature);
    }

    [Fact]
    public void A_variant_must_hold_exactly_one_value()
    {
        var body = new DBusBody();

        Assert.Throws<InvalidOperationException>(() => body.Write(new DBusVariant(w => w.Write(1).Write(2))));
        Assert.Throws<InvalidOperationException>(() => body.Write(new DBusVariant(_ => { })));
    }

    [Fact]
    public void Properties_are_a_dictionary_of_names_to_variants()
    {
        var body = new DBusBody();
        body.Write([new DBusProperty("A", 1), new DBusProperty("B", "b")]);

        Assert.Equal("a{sv}", body.Signature);
        var entries = Assert.IsType<DBusArray>(Assert.Single(body.Values)).Items.Cast<DBusStructValue>().ToList();
        Assert.All(entries, entry => Assert.Equal("{sv}", entry.Signature));
        Assert.Equal<object>(["A", "B"], entries.Select(entry => Bodies.Scalar(entry.Fields[0])));
        Assert.Equal(1, Bodies.Scalar(Assert.IsType<DBusVariantValue>(entries[0].Fields[1]).Value));
    }

    [Fact]
    public void An_array_of_variants_holds_each_value_with_its_own_signature()
    {
        var body = new DBusBody();
        body.Write([DBusVariant.Of(new Pair(1, "a")), "b"]);

        Assert.Equal("av", body.Signature);
        var items = Assert.IsType<DBusArray>(Assert.Single(body.Values)).Items.Cast<DBusVariantValue>().ToList();
        Assert.Equal(["(is)", "s"], items.Select(item => item.Value.Signature));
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

    /// <summary>Declares (is) but writes only the number.</summary>
    private sealed record HalfPair(int Number) : IDBusStruct<HalfPair>
    {
        public static string Signature => "(is)";

        public static HalfPair Decode(IDBusReader reader)
        {
            return new HalfPair(reader.ReadInt32());
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Number);
        }
    }
}