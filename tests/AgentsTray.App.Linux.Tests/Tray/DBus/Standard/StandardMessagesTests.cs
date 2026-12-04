using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard.Requests;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;
using AgentsTray.App.Linux.Tray.DBus.Standard.Signals;
using AgentsTray.App.Linux.Tray.DBus.Types;

namespace AgentsTray.App.Linux.Tests.Tray.DBus.Standard;

public class StandardMessagesTests
{
    [Fact]
    public void Properties_requests_read_the_interface_and_the_property()
    {
        Assert.Equal(
            new GetPropertyRequest("org.example.A", "Version"),
            GetPropertyRequest.Decode(Bodies.Reader(w => w.Write("org.example.A").Write("Version"))));
        Assert.Equal(
            new GetAllPropertiesRequest("org.example.A"),
            GetAllPropertiesRequest.Decode(Bodies.Reader(w => w.Write("org.example.A"))));
        Assert.Equal(
            new SetPropertyRequest("org.example.A", "Title"),
            SetPropertyRequest.Decode(
                Bodies.Reader(w => w.Write("org.example.A").Write("Title").Write((DBusVariant)"x"))));
    }

    [Fact]
    public void Properties_requests_belong_to_the_properties_interface()
    {
        Assert.Equal("org.freedesktop.DBus.Properties", GetPropertyRequest.Interface);
        Assert.Equal(("Get", "GetAll", "Set"),
            (GetPropertyRequest.Member, GetAllPropertiesRequest.Member, SetPropertyRequest.Member));
    }

    [Fact]
    public void Properties_responses_write_a_variant_or_a_dictionary()
    {
        Assert.Equal("v", Bodies.Encode(new PropertyResponse(3u)).Signature);
        Assert.Equal("a{sv}", Bodies.Encode(new PropertiesResponse([new DBusProperty("A", 1)])).Signature);
    }

    [Fact]
    public void NameHasOwner_asks_the_bus_about_a_name()
    {
        var request = new NameHasOwnerRequest("org.kde.StatusNotifierWatcher");

        Assert.Equal(
            new DBusTarget("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "NameHasOwner"),
            request.Target);
        var body = Bodies.Encode(request);
        Assert.Equal("s", body.Signature);
        Assert.Equal("org.kde.StatusNotifierWatcher", Bodies.Scalar(body.Values[0]));
        Assert.True(NameHasOwnerResponse.Decode(Bodies.Reader(w => w.Write(true))).HasOwner);
    }

    [Fact]
    public void NameOwnerChanged_reads_the_name_and_both_owners()
    {
        var signal =
            NameOwnerChangedSignal.Decode(Bodies.Reader(w => w.Write("org.example.A").Write("").Write(":1.24")));

        Assert.Equal(new NameOwnerChangedSignal("org.example.A", "", ":1.24"), signal);
        Assert.Equal(("org.freedesktop.DBus", "NameOwnerChanged"),
            (NameOwnerChangedSignal.Interface, NameOwnerChangedSignal.Member));
    }

    [Fact]
    public void An_empty_response_has_no_body()
    {
        Assert.Equal("", Bodies.Encode(EmptyResponse.Instance).Signature);
        Assert.Same(EmptyResponse.Instance, EmptyResponse.Decode(Bodies.Empty()));
    }

    [Fact]
    public void A_bus_match_names_the_bus_as_sender_and_path()
    {
        Assert.Equal(new DBusMatch("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.example.A"),
            DBusMatch.FromBus("org.example.A"));
    }
}