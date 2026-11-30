using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.StatusNotifier;
using AgentsTray.Core.Design;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.App.Linux.Tests.Tray.StatusNotifier;

public sealed class StatusNotifierItemTests : IDisposable
{
    private const string Interface = "org.kde.StatusNotifierItem";

    private readonly StatusNotifierItem _item;

    public StatusNotifierItemTests()
    {
        var menu = new DBusMenu(action =>
        {
            action();
            return Task.CompletedTask;
        }, () => Task.CompletedTask, NullLogger<DBusMenu>.Instance);
        _item = new StatusNotifierItem(NullLogger<StatusNotifierItem>.Instance, menu);
    }

    public void Dispose()
    {
        _item.Dispose();
    }

    [Theory]
    [InlineData("Activate")]
    [InlineData("SecondaryActivate")]
    public async Task A_click_raises_Activated_with_where_it_was(string member)
    {
        TrayClick? click = null;
        _item.Activated += (_, value) => click = value;

        var reply = await Call(Interface, member, Bodies.Reader(w => w.Write(10).Write(20)));

        Assert.Same(EmptyResponse.Instance, reply);
        Assert.Equal(new TrayClick(10, 20), click);
    }

    [Fact]
    public async Task A_context_menu_request_raises_ContextMenuRequested()
    {
        TrayClick? click = null;
        _item.ContextMenuRequested += (_, value) => click = value;

        await Call(Interface, "ContextMenu", Bodies.Reader(w => w.Write(3).Write(4)));

        Assert.Equal(new TrayClick(3, 4), click);
    }

    [Fact]
    public async Task The_activation_token_is_taken_once()
    {
        await Call(Interface, "ProvideXdgActivationToken", Bodies.Reader(w => w.Write("t-1")));

        Assert.Equal("t-1", _item.TakeActivationToken());
        Assert.Null(_item.TakeActivationToken());
    }

    [Fact]
    public async Task Scrolling_is_accepted()
    {
        Assert.Same(EmptyResponse.Instance,
            await Call(Interface, "Scroll", Bodies.Reader(w => w.Write(1).Write("vertical"))));
    }

    [Fact]
    public async Task The_properties_describe_the_icon_the_tooltip_and_the_menu()
    {
        _item.Update(new IconBitmap(1, 1, [10, 20, 30, 255]), "Agents · 2 active");

        var properties = await GetAll();

        Assert.Equal(
            [
                "Category", "Id", "Title", "Status", "WindowId", "IconName", "IconPixmap", "IconAccessibleDesc",
                "ToolTip", "ItemIsMenu", "Menu"
            ],
            properties.Keys);
        Assert.Equal("Agents · 2 active", Bodies.Scalar(properties["IconAccessibleDesc"]));
        Assert.Equal(new DBusObjectPath("/MenuBar"), Bodies.Scalar(properties["Menu"]));
        var pixmap =
            Assert.IsType<DBusStructValue>(
                Assert.Single(Assert.IsType<DBusArray>(Bodies.Unwrap(properties["IconPixmap"])).Items));
        Assert.Equal(new byte[] { 255, 10, 20, 30 }, Assert.IsType<DBusBytes>(pixmap.Fields[2]).Value);
        var toolTip = Assert.IsType<DBusStructValue>(Bodies.Unwrap(properties["ToolTip"]));
        Assert.Equal("Agents · 2 active", Bodies.Scalar(toolTip.Fields[3]));
    }

    [Fact]
    public async Task Before_the_first_update_the_icon_has_no_pixmaps()
    {
        var properties = await GetAll();

        var pixmaps = Assert.IsType<DBusArray>(Bodies.Unwrap(properties["IconPixmap"]));
        Assert.Equal("a(iiay)", pixmaps.Signature);
        Assert.Empty(pixmaps.Items);
    }

    [Fact]
    public void The_object_is_the_status_notifier_item()
    {
        Assert.Equal(("/StatusNotifierItem", Interface), (_item.Path, _item.Interface));
        Assert.True(_item.InterfaceXml.Span.IndexOf("<property name=\"IconAccessibleDesc\""u8) >= 0);
    }

    private ValueTask<IDBusMessage> Call(string interfaceName, string member, IDBusReader body)
    {
        return _item.HandleAsync(interfaceName, member, body);
    }

    private async Task<Dictionary<string, DBusVariant>> GetAll()
    {
        var reply = await Call("org.freedesktop.DBus.Properties", "GetAll", Bodies.Reader(w => w.Write(Interface)));
        return Assert.IsType<PropertiesResponse>(reply).Properties.ToDictionary(p => p.Name, p => p.Value);
    }
}