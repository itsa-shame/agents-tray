using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.StatusNotifier;
using AgentsTray.App.Linux.Tray.StatusNotifier.Properties;
using AgentsTray.App.Linux.Tray.StatusNotifier.Requests;
using AgentsTray.App.Linux.Tray.StatusNotifier.Signals;

using ToolTip = AgentsTray.App.Linux.Tray.StatusNotifier.Properties.ToolTip;

namespace AgentsTray.App.Linux.Tests.Tray.StatusNotifier;

public class StatusNotifierMessagesTests
{
    [Fact]
    public void Requests_belong_to_the_item_interface()
    {
        Assert.All(
            [
                ActivateRequest.Interface, SecondaryActivateRequest.Interface, ContextMenuRequest.Interface,
                ScrollRequest.Interface,
                ProvideXdgActivationTokenRequest.Interface
            ],
            name => Assert.Equal("org.kde.StatusNotifierItem", name));
        Assert.Equal(
            ["Activate", "SecondaryActivate", "ContextMenu", "Scroll", "ProvideXdgActivationToken"],
            [
                ActivateRequest.Member, SecondaryActivateRequest.Member, ContextMenuRequest.Member,
                ScrollRequest.Member,
                ProvideXdgActivationTokenRequest.Member
            ]);
    }

    [Fact]
    public void Clicks_read_where_they_were()
    {
        Assert.Equal(new ActivateRequest(10, 20), ActivateRequest.Decode(Bodies.Reader(w => w.Write(10).Write(20))));
        Assert.Equal(new SecondaryActivateRequest(1, 2),
            SecondaryActivateRequest.Decode(Bodies.Reader(w => w.Write(1).Write(2))));
        Assert.Equal(new ContextMenuRequest(3, 4), ContextMenuRequest.Decode(Bodies.Reader(w => w.Write(3).Write(4))));
    }

    [Fact]
    public void Scroll_and_the_activation_token_read_their_arguments()
    {
        Assert.Equal(new ScrollRequest(-1, "vertical"),
            ScrollRequest.Decode(Bodies.Reader(w => w.Write(-1).Write("vertical"))));
        Assert.Equal(new ProvideXdgActivationTokenRequest("t-1"),
            ProvideXdgActivationTokenRequest.Decode(Bodies.Reader(w => w.Write("t-1"))));
    }

    [Fact]
    public void The_icon_signals_have_no_body()
    {
        Assert.Equal("", Bodies.Encode(new NewIconSignal()).Signature);
        Assert.Equal("", Bodies.Encode(new NewToolTipSignal()).Signature);
        Assert.Equal(("org.kde.StatusNotifierItem", "NewIcon"), (NewIconSignal.Interface, NewIconSignal.Member));
        Assert.Equal(("org.kde.StatusNotifierItem", "NewToolTip"),
            (NewToolTipSignal.Interface, NewToolTipSignal.Member));
    }

    [Fact]
    public void Registration_goes_to_the_watcher_with_the_service_name()
    {
        var request = new RegisterStatusNotifierItemRequest("org.kde.StatusNotifierItem-1-1");

        Assert.Equal(
            new DBusTarget("org.kde.StatusNotifierWatcher", "/StatusNotifierWatcher", "org.kde.StatusNotifierWatcher",
                "RegisterStatusNotifierItem"),
            request.Target);
        var body = Bodies.Encode(request);
        Assert.Equal("s", body.Signature);
        Assert.Equal("org.kde.StatusNotifierItem-1-1", Bodies.Scalar(body.Values[0]));
    }

    [Fact]
    public void Pixmaps_and_the_tooltip_write_their_structures()
    {
        var pixmap = new IconPixmap(1, 1, [255, 0, 0, 0]);

        Assert.Equal("(iiay)", Bodies.Unwrap(DBusVariant.Of(pixmap)).Signature);
        Assert.Equal("(sa(iiay)ss)",
            Bodies.Unwrap(DBusVariant.Of(new ToolTip("", [pixmap], "Agents", "text"))).Signature);
    }
}