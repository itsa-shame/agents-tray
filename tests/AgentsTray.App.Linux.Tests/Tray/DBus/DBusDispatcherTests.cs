using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;
using AgentsTray.App.Linux.Tray.DBus.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.App.Linux.Tests.Tray.DBus;

public class DBusDispatcherTests
{
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string UnknownMethod = "org.freedesktop.DBus.Error.UnknownMethod";
    private const string Fake = "org.example.Fake";

    private readonly FakeObject _target = new(NullLogger.Instance);

    [Fact]
    public async Task A_command_goes_to_the_handler_of_its_method()
    {
        var reply = await Call(Fake, "Echo", Bodies.Reader(w => w.Write("hi")));

        Assert.Equal(new EchoResponse("hi"), reply);
        Assert.Equal(["hi"], _target.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_command_without_an_interface_means_the_object_s_own(string? interfaceName)
    {
        var reply = await Call(interfaceName, "Echo", Bodies.Reader(w => w.Write("hi")));

        Assert.Equal(new EchoResponse("hi"), reply);
    }

    [Fact]
    public async Task An_asynchronous_handler_is_awaited()
    {
        var reply = await Call(Fake, "Later", Bodies.Empty());

        Assert.Same(EmptyResponse.Instance, reply);
    }

    [Theory]
    [InlineData(Fake, "Nope")]
    [InlineData("org.example.Other", "Echo")]
    public async Task An_unknown_method_is_UnknownMethod(string interfaceName, string member)
    {
        var reply = await Call(interfaceName, member, Bodies.Empty());

        Assert.Equal(UnknownMethod, Assert.IsType<DBusError>(reply).Name);
        Assert.Empty(_target.Calls);
    }

    [Fact]
    public void A_method_gets_one_handler()
    {
        Assert.Throws<ArgumentException>(_target.AddEchoAgain);
    }

    [Fact]
    public async Task A_body_that_does_not_match_the_request_is_InvalidArgs()
    {
        var reply = await Call(Fake, "Echo", Bodies.Reader(w => w.Write(5)));

        Assert.Equal("org.freedesktop.DBus.Error.InvalidArgs", Assert.IsType<DBusError>(reply).Name);
        Assert.Empty(_target.Calls);
    }

    [Theory]
    [InlineData(Fake)]
    [InlineData("")]
    public async Task GetAll_on_the_own_interface_or_any_returns_its_properties(string interfaceName)
    {
        var reply = await Call(PropertiesInterface, "GetAll", Bodies.Reader(w => w.Write(interfaceName)));

        var properties = Assert.IsType<PropertiesResponse>(reply).Properties;
        Assert.Equal(["Version", "Title"], properties.Select(p => p.Name));
    }

    [Theory]
    [InlineData("org.freedesktop.DBus.Properties")]
    [InlineData("org.freedesktop.DBus.Introspectable")]
    [InlineData("org.freedesktop.DBus.Peer")]
    public async Task GetAll_on_a_standard_interface_is_empty(string interfaceName)
    {
        var reply = await Call(PropertiesInterface, "GetAll", Bodies.Reader(w => w.Write(interfaceName)));

        Assert.Empty(Assert.IsType<PropertiesResponse>(reply).Properties);
    }

    [Fact]
    public async Task GetAll_on_another_interface_is_UnknownInterface()
    {
        var reply = await Call(PropertiesInterface, "GetAll", Bodies.Reader(w => w.Write("org.example.Nope")));

        var error = Assert.IsType<DBusError>(reply);
        Assert.Equal("org.freedesktop.DBus.Error.UnknownInterface", error.Name);
        Assert.Equal("org.example.Nope", error.Message);
    }

    [Fact]
    public async Task Get_returns_the_value_of_the_property()
    {
        var reply = await Call(PropertiesInterface, "Get", Bodies.Reader(w => w.Write(Fake).Write("Version")));

        Assert.Equal(3u, Bodies.Scalar(Assert.IsType<PropertyResponse>(reply).Value));
    }

    [Theory]
    [InlineData(Fake, "Nope")]
    [InlineData("org.freedesktop.DBus.Peer", "Version")]
    public async Task Get_of_a_missing_property_is_UnknownProperty(string interfaceName, string name)
    {
        var reply = await Call(PropertiesInterface, "Get", Bodies.Reader(w => w.Write(interfaceName).Write(name)));

        var error = Assert.IsType<DBusError>(reply);
        Assert.Equal("org.freedesktop.DBus.Error.UnknownProperty", error.Name);
        Assert.Equal(name, error.Message);
    }

    [Fact]
    public async Task Set_of_a_property_is_refused_as_read_only()
    {
        var reply = await Call(PropertiesInterface, "Set",
            Bodies.Reader(w => w.Write(Fake).Write("Title").Write((DBusVariant)"x")));

        var error = Assert.IsType<DBusError>(reply);
        Assert.Equal("org.freedesktop.DBus.Error.PropertyReadOnly", error.Name);
        Assert.Equal("Title", error.Message);
    }

    [Fact]
    public async Task Set_of_a_missing_property_is_UnknownProperty()
    {
        var reply = await Call(PropertiesInterface, "Set",
            Bodies.Reader(w => w.Write(Fake).Write("Nope").Write((DBusVariant)"x")));

        Assert.Equal("org.freedesktop.DBus.Error.UnknownProperty", Assert.IsType<DBusError>(reply).Name);
    }

    private ValueTask<IDBusMessage> Call(string? interfaceName, string member, IDBusReader body)
    {
        return _target.HandleAsync(interfaceName, member, body);
    }

    private sealed class FakeObject : DBusDispatcher
    {
        public FakeObject(ILogger logger)
            : base("/Fake", Fake, ReadOnlyMemory<byte>.Empty, logger)
        {
            Register<EchoRequest>(request =>
            {
                Calls.Add(request.Text);
                return new EchoResponse(request.Text);
            });
            Register<LaterRequest>(async _ =>
            {
                await Task.Yield();
                return EmptyResponse.Instance;
            });
        }

        public List<string> Calls { get; } = [];

        public void AddEchoAgain()
        {
            Register<EchoRequest>(_ => EmptyResponse.Instance);
        }

        protected override IReadOnlyList<DBusProperty> Properties()
        {
            return [new("Version", 3u), new("Title", "Fake")];
        }
    }

    private sealed record EchoRequest(string Text) : IDBusRequest<EchoRequest>
    {
        public static string Interface => Fake;

        public static string Member => "Echo";

        public static EchoRequest Decode(IDBusReader reader)
        {
            return new EchoRequest(reader.ReadString());
        }

        public void Encode(IDBusWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    private sealed record LaterRequest : IDBusRequest<LaterRequest>
    {
        public static string Interface => Fake;

        public static string Member => "Later";

        public static LaterRequest Decode(IDBusReader reader)
        {
            return new LaterRequest();
        }

        public void Encode(IDBusWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    private sealed record EchoResponse(string Text) : IDBusMessage<EchoResponse>
    {
        public static EchoResponse Decode(IDBusReader reader)
        {
            throw new NotImplementedException();
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Text);
        }
    }
}