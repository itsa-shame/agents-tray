using System.Globalization;
using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.Menu.Requests;
using AgentsTray.App.Linux.Tray.Menu.Responses;
using AgentsTray.App.Linux.Tray.Menu.Signals;
using AgentsTray.Core.Presentation;
using AgentsTray.Domain;
using AgentsTray.UI.Platform;
using Microsoft.Extensions.Logging;

using LayoutNode = AgentsTray.Core.Presentation.MenuLayoutNode<AgentsTray.UI.Platform.MenuEntry>;

namespace AgentsTray.App.Linux.Tray.Menu;

/// <summary>
///     The tray menu exported as com.canonical.dbusmenu: the panel (Waybar, Plasma, the GNOME AppIndicator extension)
///     draws
///     it and reports clicks back. Item 0 is the root. The items' ids come from <see cref="StableMenuIds{T}" />: one key,
///     one
///     id, one set of properties. The menu is rebuilt when the root is about to show, not for a submenu: a rebuild while a
///     submenu opened recreated the items and closed it again.
/// </summary>
internal sealed class DBusMenu : DBusDispatcher
{
    public const string ObjectPath = "/MenuBar";
    public const string InterfaceName = "com.canonical.dbusmenu";
    private const string MenuError = "com.canonical.dbusmenu.Error";
    private const int RootId = 0;

    /// <summary>com.canonical.dbusmenu (version 3) as this menu implements it, for hosts that introspect the object.</summary>
    private static readonly ReadOnlyMemory<byte> Xml = """
                                                       <interface name="com.canonical.dbusmenu">
                                                         <property name="Version" type="u" access="read"/>
                                                         <property name="TextDirection" type="s" access="read"/>
                                                         <property name="Status" type="s" access="read"/>
                                                         <property name="IconThemePath" type="as" access="read"/>
                                                         <method name="GetLayout"><arg name="parentId" type="i" direction="in"/><arg name="recursionDepth" type="i" direction="in"/><arg name="propertyNames" type="as" direction="in"/><arg name="revision" type="u" direction="out"/><arg name="layout" type="(ia{sv}av)" direction="out"/></method>
                                                         <method name="GetGroupProperties"><arg name="ids" type="ai" direction="in"/><arg name="propertyNames" type="as" direction="in"/><arg name="properties" type="a(ia{sv})" direction="out"/></method>
                                                         <method name="GetProperty"><arg name="id" type="i" direction="in"/><arg name="name" type="s" direction="in"/><arg name="value" type="v" direction="out"/></method>
                                                         <method name="Event"><arg name="id" type="i" direction="in"/><arg name="eventId" type="s" direction="in"/><arg name="data" type="v" direction="in"/><arg name="timestamp" type="u" direction="in"/></method>
                                                         <method name="EventGroup"><arg name="events" type="a(isvu)" direction="in"/><arg name="idErrors" type="ai" direction="out"/></method>
                                                         <method name="AboutToShow"><arg name="id" type="i" direction="in"/><arg name="needUpdate" type="b" direction="out"/></method>
                                                         <method name="AboutToShowGroup"><arg name="ids" type="ai" direction="in"/><arg name="updatesNeeded" type="ai" direction="out"/><arg name="idErrors" type="ai" direction="out"/></method>
                                                         <signal name="LayoutUpdated"><arg name="revision" type="u"/><arg name="parent" type="i"/></signal>
                                                       </interface>

                                                       """u8.ToArray();

    private static readonly DBusProperty[] MenuProperties =
    [
        new("Version", 3u),
        new("TextDirection", "ltr"),
        new("Status", "normal"),
        new("IconThemePath", DBusVariant.From([]))
    ];

    private static readonly DBusProperty SeparatorType = new("type", "separator");
    private static readonly DBusProperty SubmenuDisplay = new("children-display", "submenu");
    private static readonly DBusProperty CheckmarkToggle = new("toggle-type", "checkmark");
    private static readonly DBusProperty ToggledOn = new("toggle-state", 1);
    private static readonly DBusProperty Disabled = new("enabled", false);
    private static readonly DBusProperty[] RootProperties = [SubmenuDisplay];
    private readonly Lock _gate = new();
    private readonly StableMenuIds<MenuEntry> _ids = new(KeyOf, ChildrenOf);

    private readonly Func<Action, Task> _onUiThread;
    private readonly Func<Task> _refresh;
    private MenuLayout<MenuEntry> _layout = MenuLayout<MenuEntry>.Empty;

    /// <param name="onUiThread">Runs a command on the UI thread.</param>
    /// <param name="refresh">Asks the controller for a fresh menu (it arrives through <see cref="Update" />).</param>
    /// <param name="logger">Where a failing command is reported.</param>
    public DBusMenu(Func<Action, Task> onUiThread, Func<Task> refresh, ILogger<DBusMenu> logger)
        : base(ObjectPath, InterfaceName, Xml, logger)
    {
        _onUiThread = onUiThread;
        _refresh = refresh;
        Register<GetLayoutRequest>(request => GetLayout(request.ParentId));
        Register<GetGroupPropertiesRequest>(request => GetGroupProperties(request.Ids));
        Register<GetMenuPropertyRequest>(_ => new DBusError(MenuError, "Not supported"));
        Register<MenuEventRequest>(request => OnEvent(request.Id, request.EventId));
        Register<MenuEventGroupRequest>(OnEventGroup);
        Register<AboutToShowRequest>(async request => new AboutToShowResponse(request.Id == RootId && await RefreshAsync()));
        Register<AboutToShowGroupRequest>(async request =>
            new AboutToShowGroupResponse(request.Ids.Contains(RootId) && await RefreshAsync() ? [RootId] : [], []));
    }

    /// <summary>The current layout: replaced whole by <see cref="Update" />, read without the gate.</summary>
    private MenuLayout<MenuEntry> Layout => Volatile.Read(ref _layout);

    /// <summary>Replaces the menu (its commands always, for their current state) and tells the panel when its layout changed.</summary>
    public void Update(IReadOnlyList<MenuEntry> entries)
    {
        MenuLayout<MenuEntry> before;
        MenuLayout<MenuEntry> after;
        lock (_gate)
        {
            before = _layout;
            after = _ids.Next(before, entries);
            Volatile.Write(ref _layout, after);
        }

        if (after.Revision != before.Revision) Emit(new LayoutUpdatedSignal(after.Revision, RootId));
    }

    protected override IReadOnlyList<DBusProperty> Properties()
    {
        return MenuProperties;
    }

    /// <summary>Asks the controller for a fresh menu; true when its layout changed.</summary>
    private async Task<bool> RefreshAsync()
    {
        var before = Layout.Revision;
        await _refresh();
        return Layout.Revision != before;
    }

    /// <summary>
    ///     The subtree under parentId. recursionDepth and propertyNames are not read: the whole subtree with every property
    ///     goes out, which the specification allows. An id the layout no longer has (an item rebuilt under a new key) is an
    ///     error, not the root in its place.
    /// </summary>
    private IDBusMessage GetLayout(int parentId)
    {
        var layout = Layout;
        if (parentId == RootId)
            return new LayoutResponse(layout.Revision,
                new MenuNode(RootId, RootProperties, [.. layout.Items.Select(Node)]));

        return layout.Find(parentId) is { } parent
            ? new LayoutResponse(layout.Revision, Node(parent))
            : new DBusError(MenuError, "No menu item " + parentId.ToString(CultureInfo.InvariantCulture));
    }

    private GroupPropertiesResponse GetGroupProperties(IReadOnlyList<int> ids)
    {
        var layout = Layout;
        return new GroupPropertiesResponse([
            .. ids
                .Select(layout.Find)
                .OfType<LayoutNode>()
                .Select(node => new MenuItemProperties(node.Id, ItemProperties(node.Item)))
        ]);
    }

    private EmptyResponse OnEvent(int id, string eventId)
    {
        Run(id, eventId);
        return EmptyResponse.Instance;
    }

    private EventGroupResponse OnEventGroup(MenuEventGroupRequest request)
    {
        foreach (var menuEvent in request.Events) Run(menuEvent.Id, menuEvent.EventId);

        return new EventGroupResponse([]);
    }

    private void Run(int id, string eventId)
    {
        if (eventId == "clicked" && Layout.Find(id)?.Item is MenuCommand { IsEnabled: true } command)
            _ = RunAsync(command);
    }

    /// <summary>
    ///     Runs the command on the UI thread; a failure goes to the log at once, with the entry's text (the panel shows
    ///     nothing). Task.Run also catches a command that throws before it reaches the dispatcher.
    /// </summary>
    private Task RunAsync(MenuCommand command)
    {
        return Task.Run(() => _onUiThread(command.Run)).ContinueWith(
            task => Logger.LogError(task.Exception!.GetBaseException(), "tray menu: \"{Command}\" failed",
                command.Text),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    private static MenuNode Node(LayoutNode node)
    {
        return new MenuNode(node.Id, ItemProperties(node.Item), [.. node.Children.Select(Node)]);
    }

    /// <summary>Everything an item's properties come from: one key, one id, one set of properties.</summary>
    private static string KeyOf(MenuEntry entry)
    {
        return entry switch
        {
            MenuSeparator => "-",
            SubMenu sub => "submenu:" + sub.Text,
            MenuCommand command => $"command:{(command.IsChecked ? 1 : 0)}{(command.IsEnabled ? 1 : 0)}:{command.Text}",
            _ => "?"
        };
    }

    private static IReadOnlyList<MenuEntry> ChildrenOf(MenuEntry entry)
    {
        return entry is SubMenu sub ? sub.Items : [];
    }

    private static IReadOnlyList<DBusProperty> ItemProperties(MenuEntry entry)
    {
        return entry is MenuCommand { IsEnabled: false } ? [.. BaseProperties(entry), Disabled] : BaseProperties(entry);
    }

    private static IReadOnlyList<DBusProperty> BaseProperties(MenuEntry entry)
    {
        return entry switch
        {
            MenuSeparator => [SeparatorType],
            SubMenu sub => [Label(sub.Text), SubmenuDisplay],
            MenuCommand { IsChecked: true } command => [Label(command.Text), CheckmarkToggle, ToggledOn],
            MenuCommand command => [Label(command.Text)],
            _ => []
        };
    }

    private static DBusProperty Label(string text)
    {
        return new DBusProperty("label", Escape(text));
    }

    /// <summary>dbusmenu labels use '_' for access keys; folder names keep theirs.</summary>
    private static string Escape(string text)
    {
        return text.Replace("_", "__", StringComparison.Ordinal);
    }
}