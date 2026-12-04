using System.Collections.Concurrent;
using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard;
using AgentsTray.App.Linux.Tray.DBus.Standard.Responses;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.Menu.Responses;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Platform;

namespace AgentsTray.App.Linux.Tests.Tray.Menu;

public sealed class DBusMenuTests
{
    private const string Interface = "com.canonical.dbusmenu";

    private readonly ListLogger<DBusMenu> _lines = new();
    private readonly DBusMenu _menu;
    private readonly ConcurrentQueue<string> _ran = new();
    private Action? _onRefresh;
    private int _refreshes;

    public DBusMenuTests()
    {
        _menu = new DBusMenu(
            action =>
            {
                action();
                return Task.CompletedTask;
            },
            () =>
            {
                _refreshes++;
                _onRefresh?.Invoke();
                return Task.CompletedTask;
            },
            _lines);
    }


    [Fact]
    public async Task The_layout_of_the_root_numbers_the_items_from_one()
    {
        _menu.Update([Command("Open"), new MenuSeparator(), new SubMenu("Language", [Command("English")])]);

        var layout = Assert.IsType<LayoutResponse>(await GetLayout(0));

        Assert.Equal(2u, layout.Revision);
        Assert.Equal(0, layout.Root.Id);
        Assert.Equal([1, 2, 3], layout.Root.Children.Select(n => n.Id));
        Assert.Equal([4], layout.Root.Children[2].Children.Select(n => n.Id));
        Assert.Equal(["children-display"], layout.Root.Properties.Select(p => p.Name));
    }

    [Fact]
    public async Task The_layout_of_a_submenu_is_its_subtree()
    {
        _menu.Update([Command("Open"), new SubMenu("Language", [Command("English"), Command("Русский")])]);

        var layout = Assert.IsType<LayoutResponse>(await GetLayout(2));

        Assert.Equal(2, layout.Root.Id);
        Assert.Equal([3, 4], layout.Root.Children.Select(n => n.Id));
    }

    [Fact]
    public async Task The_layout_of_an_unknown_id_is_a_menu_error()
    {
        _menu.Update([Command("Open")]);

        var error = Assert.IsType<DBusError>(await GetLayout(99));

        Assert.Equal(new DBusError("com.canonical.dbusmenu.Error", "No menu item 99"), error);
    }

    [Fact]
    public async Task Items_carry_their_label_toggle_and_state()
    {
        _menu.Update([
            Command("my_folder"),
            new MenuCommand("English", () => { }, IsChecked: true),
            new MenuCommand("Busy", () => { }, IsEnabled: false),
            new MenuSeparator(),
            new SubMenu("Language", [])
        ]);

        var items = Assert.IsType<LayoutResponse>(await GetLayout(0)).Root.Children;

        Assert.Equal("my__folder", Value(items[0], "label"));
        Assert.Equal(("checkmark", 1), (Value(items[1], "toggle-type"), Value(items[1], "toggle-state")));
        Assert.Equal(false, Value(items[2], "enabled"));
        Assert.Equal("separator", Value(items[3], "type"));
        Assert.Equal("submenu", Value(items[4], "children-display"));
    }

    [Fact]
    public async Task Group_properties_answer_the_known_ids_only()
    {
        _menu.Update([Command("Open"), Command("Exit")]);

        var reply = await Call(Interface, "GetGroupProperties",
            Bodies.Reader(w => w.Write(new[] { 2, 99 }).Write(Array.Empty<string>())));

        var item = Assert.Single(Assert.IsType<GroupPropertiesResponse>(reply).Items);
        Assert.Equal(2, item.Id);
        Assert.Equal("Exit", Bodies.Scalar(item.Properties.Single(p => p.Name == "label").Value));
    }

    [Fact]
    public async Task A_click_runs_the_command()
    {
        _menu.Update([Command("Open"), Command("Exit")]);

        var reply = await Event(2, "clicked");

        Assert.Same(EmptyResponse.Instance, reply);
        await WaitUntil(() => _ran.Count > 0);
        Assert.Equal(["Exit"], _ran);
    }

    [Fact]
    public async Task Other_events_and_disabled_commands_run_nothing()
    {
        _menu.Update([Command("Open"), new MenuCommand("Busy", () => _ran.Enqueue("Busy"), IsEnabled: false)]);

        await Event(1, "hovered");
        await Event(2, "clicked");
        await Event(99, "clicked");
        await Task.Delay(50);

        Assert.Empty(_ran);
    }

    [Fact]
    public async Task A_failing_command_is_logged_with_its_text()
    {
        _menu.Update([new MenuCommand("Boom", () => throw new InvalidOperationException("broken"))]);

        await Event(1, "clicked");

        await WaitUntil(() => _lines.Lines.Any(line => line.Text == "tray menu: \"Boom\" failed"));
        Assert.Equal("broken", _lines.Lines.Single().Error?.Message);
    }

    [Fact]
    public async Task An_event_group_runs_each_click()
    {
        _menu.Update([Command("Open"), Command("Exit")]);

        var reply = await Call(Interface, "EventGroup",
            Bodies.Reader(w => w.Write(new[] { new RawEvent(1, "clicked"), new RawEvent(2, "clicked") })));

        Assert.Empty(Assert.IsType<EventGroupResponse>(reply).IdErrors);
        await WaitUntil(() => _ran.Count == 2);
        Assert.Equal(["Exit", "Open"], _ran.Order());
    }

    [Fact]
    public async Task About_to_show_the_root_refreshes_and_says_whether_the_layout_changed()
    {
        _menu.Update([Command("Open")]);
        _onRefresh = () => _menu.Update([Command("Open"), Command("Exit")]);

        var changed = Assert.IsType<AboutToShowResponse>(await AboutToShow(0));
        var unchanged = Assert.IsType<AboutToShowResponse>(await AboutToShow(0));

        Assert.True(changed.NeedUpdate);
        Assert.False(unchanged.NeedUpdate);
        Assert.Equal(2, _refreshes);
    }

    [Fact]
    public async Task About_to_show_a_submenu_does_not_refresh()
    {
        _menu.Update([new SubMenu("Language", [Command("English")])]);

        var reply = Assert.IsType<AboutToShowResponse>(await AboutToShow(1));

        Assert.False(reply.NeedUpdate);
        Assert.Equal(0, _refreshes);
    }

    [Fact]
    public async Task About_to_show_a_group_with_the_root_names_the_root_when_it_changed()
    {
        _menu.Update([Command("Open")]);
        _onRefresh = () => _menu.Update([Command("Exit")]);

        var reply = await Call(Interface, "AboutToShowGroup", Bodies.Reader(w => w.Write(new[] { 0, 5 })));

        var group = Assert.IsType<AboutToShowGroupResponse>(reply);
        Assert.Equal([0], group.UpdatesNeeded);
        Assert.Empty(group.IdErrors);
    }

    [Fact]
    public async Task GetProperty_is_not_supported()
    {
        var reply = await Call(Interface, "GetProperty", Bodies.Reader(w => w.Write(1).Write("label")));

        Assert.Equal(new DBusError("com.canonical.dbusmenu.Error", "Not supported"), reply);
    }

    [Fact]
    public async Task The_menu_properties_say_version_3()
    {
        var reply = await Call("org.freedesktop.DBus.Properties", "GetAll", Bodies.Reader(w => w.Write(Interface)));

        var properties = Assert.IsType<PropertiesResponse>(reply).Properties;
        Assert.Equal(["Version", "TextDirection", "Status", "IconThemePath"], properties.Select(p => p.Name));
        Assert.Equal(3u, Bodies.Scalar(properties[0].Value));
        Assert.Equal("as", Bodies.Unwrap(properties[3].Value).Signature);
    }

    [Fact]
    public void The_object_is_the_menu_bar()
    {
        Assert.Equal(("/MenuBar", Interface), (_menu.Path, _menu.Interface));
        Assert.True(_menu.InterfaceXml.Span.IndexOf("<interface name=\"com.canonical.dbusmenu\">"u8) >= 0);
    }

    private ValueTask<IDBusMessage> Call(string interfaceName, string member, IDBusReader body)
    {
        return _menu.HandleAsync(interfaceName, member, body);
    }

    private MenuCommand Command(string text)
    {
        return new MenuCommand(text, () => _ran.Enqueue(text));
    }

    private ValueTask<IDBusMessage> GetLayout(int parentId)
    {
        return Call(Interface, "GetLayout",
            Bodies.Reader(w => w.Write(parentId).Write(-1).Write(Array.Empty<string>())));
    }

    private ValueTask<IDBusMessage> Event(int id, string eventId)
    {
        return Call(Interface, "Event", Bodies.Reader(w => w.Write(id).Write(eventId).Write((DBusVariant)0).Write(0u)));
    }

    private ValueTask<IDBusMessage> AboutToShow(int id)
    {
        return Call(Interface, "AboutToShow", Bodies.Reader(w => w.Write(id)));
    }

    private static object Value(MenuNode node, string name)
    {
        return Bodies.Scalar(node.Properties.Single(p => p.Name == name).Value);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(20);

        Assert.True(condition());
    }

    private sealed record RawEvent(int Id, string EventId) : IDBusStruct<RawEvent>
    {
        public static string Signature => "(isvu)";

        public static RawEvent Decode(IDBusReader reader)
        {
            throw new NotImplementedException();
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Id).Write(EventId).Write((DBusVariant)0).Write(0u);
        }
    }
}