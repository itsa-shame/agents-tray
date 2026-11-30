using AgentsTray.App.Linux.Tray.DBus.Protocol;

namespace AgentsTray.App.Linux.Tests.Tray.DBus;

public class DBusSignatureTests
{
    [Theory]
    [InlineData("", new string[0])]
    [InlineData("biu", new[] { "b", "i", "u" })]
    [InlineData("aai", new[] { "aai" })]
    [InlineData("u(ia{sv}av)", new[] { "u", "(ia{sv}av)" })]
    [InlineData("a{sv}(iiay)as", new[] { "a{sv}", "(iiay)", "as" })]
    [InlineData("sa(iiay)ss", new[] { "s", "a(iiay)", "s", "s" })]
    public void Splits_a_signature_into_complete_types(string signature, string[] expected)
    {
        Assert.Equal(expected, DBusSignature.Split(signature));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("(ii")]
    [InlineData("a{sv")]
    [InlineData(")")]
    [InlineData("z")]
    public void A_malformed_signature_is_invalid_data(string signature)
    {
        Assert.Throws<InvalidDataException>(() => DBusSignature.Split(signature));
    }
}