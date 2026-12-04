using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.Menu.Requests;
using AgentsTray.App.Linux.Tray.Menu.Responses;
using AgentsTray.App.Linux.Tray.Menu.Signals;
using AgentsTray.Domain;

namespace AgentsTray.App.Linux.Tests.Tray.Menu;

public class MenuMessagesTests
{
    [Fact]
    public void Requests_belong_to_the_dbusmenu_interface()
    {
        Assert.All(
            [
                GetLayoutRequest.Interface, GetGroupPropertiesRequest.Interface, GetMenuPropertyRequest.Interface,
                MenuEventRequest.Interface,
                MenuEventGroupRequest.Interface, AboutToShowRequest.Interface, AboutToShowGroupRequest.Interface
            ],
            name => Assert.Equal("com.canonical.dbusmenu", name));
        Assert.Equal(
            [
                "GetLayout", "GetGroupProperties", "GetProperty", "Event", "EventGroup", "AboutToShow",
                "AboutToShowGroup"
            ],
            [
                GetLayoutRequest.Member, GetGroupPropertiesRequest.Member, GetMenuPropertyRequest.Member,
                MenuEventRequest.Member,
                MenuEventGroupRequest.Member, AboutToShowRequest.Member, AboutToShowGroupRequest.Member
            ]);
    }

    [Fact]
    public void GetLayout_reads_the_parent_the_depth_and_the_property_names()
    {
        var request = GetLayoutRequest.Decode(Bodies.Reader(w => w.Write(4).Write(-1).Write(new[] { "label" })));

        Assert.Equal((4, -1), (request.ParentId, request.RecursionDepth));
        Assert.Equal(["label"], request.PropertyNames);
    }

    [Fact]
    public void GetGroupProperties_reads_the_ids_and_the_property_names()
    {
        var request =
            GetGroupPropertiesRequest.Decode(Bodies.Reader(w => w.Write(new[] { 1, 2 }).Write(Array.Empty<string>())));

        Assert.Equal([1, 2], request.Ids);
        Assert.Empty(request.PropertyNames);
    }

    [Fact]
    public void GetProperty_reads_the_id_and_the_name()
    {
        Assert.Equal(new GetMenuPropertyRequest(3, "label"),
            GetMenuPropertyRequest.Decode(Bodies.Reader(w => w.Write(3).Write("label"))));
    }

    [Fact]
    public void Event_reads_the_id_the_event_and_the_time_and_skips_the_data()
    {
        var request =
            MenuEventRequest.Decode(Bodies.Reader(w => w.Write(5).Write("clicked").Write((DBusVariant)0).Write(42u)));

        Assert.Equal(new MenuEventRequest(5, "clicked", 42u), request);
    }

    [Fact]
    public void EventGroup_reads_each_event()
    {
        var events = new[] { new MenuEvent(1, "clicked", 7u), new MenuEvent(2, "hovered", 8u) };
        var body = Bodies.Reader(w =>
            w.Write(events.Select(e => new RawEvent(e.Id, e.EventId, e.Timestamp)).ToArray()));

        Assert.Equal(events, MenuEventGroupRequest.Decode(body).Events);
    }

    [Fact]
    public void AboutToShow_reads_the_id_or_the_ids()
    {
        Assert.Equal(new AboutToShowRequest(4), AboutToShowRequest.Decode(Bodies.Reader(w => w.Write(4))));
        Assert.Equal([0, 4], AboutToShowGroupRequest.Decode(Bodies.Reader(w => w.Write(new[] { 0, 4 }))).Ids);
    }

    [Fact]
    public void A_layout_writes_the_revision_then_the_tree_with_children_as_variants()
    {
        var leaf = new MenuNode(1, [new DBusProperty("label", "Open")], []);
        var root = new MenuNode(0, [new DBusProperty("children-display", "submenu")], [leaf]);

        var body = Bodies.Encode(new LayoutResponse(2, root));

        Assert.Equal("u(ia{sv}av)", body.Signature);
        Assert.Equal(2u, Bodies.Scalar(body.Values[0]));
        var rootFields = Assert.IsType<DBusStructValue>(body.Values[1]).Fields;
        Assert.Equal(0, Bodies.Scalar(rootFields[0]));
        var child = Assert.IsType<DBusVariantValue>(Assert.Single(Assert.IsType<DBusArray>(rootFields[2]).Items)).Value;
        Assert.Equal("(ia{sv}av)", child.Signature);
        Assert.Equal(1, Bodies.Scalar(Assert.IsType<DBusStructValue>(child).Fields[0]));
    }

    [Fact]
    public void Responses_write_their_signatures()
    {
        Assert.Equal("a(ia{sv})",
            Bodies.Encode(new GroupPropertiesResponse([new MenuItemProperties(1, [])])).Signature);
        Assert.Equal("b", Bodies.Encode(new AboutToShowResponse(true)).Signature);
        Assert.Equal("aiai", Bodies.Encode(new AboutToShowGroupResponse([0], [])).Signature);
        Assert.Equal("ai", Bodies.Encode(new EventGroupResponse([])).Signature);
    }

    [Fact]
    public void LayoutUpdated_writes_the_revision_and_the_parent()
    {
        var body = Bodies.Encode(new LayoutUpdatedSignal(5, 0));

        Assert.Equal("ui", body.Signature);
        Assert.Equal<object>([5u, 0], body.Values.Select(Bodies.Scalar));
        Assert.Equal(("com.canonical.dbusmenu", "LayoutUpdated"),
            (LayoutUpdatedSignal.Interface, LayoutUpdatedSignal.Member));
    }

    /// <summary>One event as a panel sends it: (isvu), the data a variant.</summary>
    private sealed record RawEvent(int Id, string EventId, uint Timestamp) : IDBusStruct<RawEvent>
    {
        public static string Signature => "(isvu)";

        public static RawEvent Decode(IDBusReader reader)
        {
            throw new NotImplementedException();
        }

        public void Encode(IDBusWriter writer)
        {
            writer.Write(Id).Write(EventId).Write((DBusVariant)0).Write(Timestamp);
        }
    }
}