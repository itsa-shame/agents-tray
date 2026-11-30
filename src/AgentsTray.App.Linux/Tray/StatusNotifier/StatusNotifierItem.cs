using System.Globalization;
using AgentsTray.App.Linux.Tray.DBus;
using AgentsTray.App.Linux.Tray.DBus.Protocol;
using AgentsTray.App.Linux.Tray.DBus.Standard.Requests;
using AgentsTray.App.Linux.Tray.DBus.Standard.Signals;
using AgentsTray.App.Linux.Tray.DBus.Types;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.StatusNotifier.Properties;
using AgentsTray.App.Linux.Tray.StatusNotifier.Requests;
using AgentsTray.App.Linux.Tray.StatusNotifier.Signals;
using AgentsTray.Core.Design;
using Microsoft.Extensions.Logging;
using Tmds.DBus.Protocol;
using ToolTip = AgentsTray.App.Linux.Tray.StatusNotifier.Properties.ToolTip;

namespace AgentsTray.App.Linux.Tray.StatusNotifier;

/// <summary>
///     The tray icon as a StatusNotifierItem (the freedesktop/KDE tray protocol that Waybar, KDE Plasma and the GNOME
///     AppIndicator extension host). Click = Activate, right click = the exported menu. Owns the app's connection to the
///     session bus, and registers again whenever the panel's StatusNotifierWatcher (re)appears.
/// </summary>
internal sealed class StatusNotifierItem : DBusDispatcher, IDisposable
{
    public const string ObjectPath = "/StatusNotifierItem";
    public const string InterfaceName = "org.kde.StatusNotifierItem";

    /// <summary>org.kde.StatusNotifierItem as this item implements it (KDE's specification plus ProvideXdgActivationToken).</summary>
    private static readonly ReadOnlyMemory<byte> Xml = """
                                                       <interface name="org.kde.StatusNotifierItem">
                                                         <property name="Category" type="s" access="read"/>
                                                         <property name="Id" type="s" access="read"/>
                                                         <property name="Title" type="s" access="read"/>
                                                         <property name="Status" type="s" access="read"/>
                                                         <property name="WindowId" type="i" access="read"/>
                                                         <property name="IconName" type="s" access="read"/>
                                                         <property name="IconPixmap" type="a(iiay)" access="read"/>
                                                         <property name="IconAccessibleDesc" type="s" access="read"/>
                                                         <property name="ToolTip" type="(sa(iiay)ss)" access="read"/>
                                                         <property name="ItemIsMenu" type="b" access="read"/>
                                                         <property name="Menu" type="o" access="read"/>
                                                         <method name="ProvideXdgActivationToken"><arg name="token" type="s" direction="in"/></method>
                                                         <method name="ContextMenu"><arg name="x" type="i" direction="in"/><arg name="y" type="i" direction="in"/></method>
                                                         <method name="Activate"><arg name="x" type="i" direction="in"/><arg name="y" type="i" direction="in"/></method>
                                                         <method name="SecondaryActivate"><arg name="x" type="i" direction="in"/><arg name="y" type="i" direction="in"/></method>
                                                         <method name="Scroll"><arg name="delta" type="i" direction="in"/><arg name="orientation" type="s" direction="in"/></method>
                                                         <signal name="NewIcon"/>
                                                         <signal name="NewToolTip"/>
                                                       </interface>

                                                       """u8.ToArray();

    private readonly Lock _gate = new();

    private readonly DBusMenu _menu;
    private readonly CancellationTokenSource _stop = new();
    private string? _activationToken;
    private DBusConnection? _connection;
    private IDisposable? _hostWatch;
    private IconBitmap? _icon;
    private string _serviceName = "";
    private string _tooltip = "";

    public StatusNotifierItem(ILogger<StatusNotifierItem> logger, DBusMenu menu)
        : base(ObjectPath, InterfaceName, Xml, logger)
    {
        _menu = menu;
        Register<ProvideXdgActivationTokenRequest>(request => Remember(request.Token));
        Register<ActivateRequest>(request => Raise(Activated, new TrayClick(request.X, request.Y)));
        Register<SecondaryActivateRequest>(request => Raise(Activated, new TrayClick(request.X, request.Y)));
        Register<ContextMenuRequest>(request => Raise(ContextMenuRequested, new TrayClick(request.X, request.Y)));
        Register<ScrollRequest>(_ => EmptyResponse.Instance);
    }

    /// <summary>Synchronous: the shell disposes it on the UI thread while the app exits.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        _hostWatch?.Dispose();
        _connection?.Dispose();
        _stop.Dispose();
    }

    /// <summary>Raised on a thread-pool thread, with where the panel says the click was ((0, 0) when it does not say).</summary>
    public event EventHandler<TrayClick>? Activated;

    /// <summary>
    ///     Raised on a thread-pool thread (hosts without dbusmenu ask for a context menu this way), with the click's
    ///     position.
    /// </summary>
    public event EventHandler<TrayClick>? ContextMenuRequested;

    /// <summary>Connects to the session bus, exports the item and the menu, and registers with the watcher once there is one.</summary>
    public async Task StartAsync(string busAddress)
    {
        var connection = new DBusConnection(busAddress);
        await connection.ConnectAsync();
        _connection = connection;
        Export(connection);
        _menu.Export(connection);
        _serviceName = $"org.kde.StatusNotifierItem-{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}-1";
        await connection.RequestNameAsync(_serviceName, RequestNameOptions.Default);
        _ = WatchConnectionAsync(connection);
        await WatchHostAsync();
    }

    public void Update(IconBitmap icon, string tooltip)
    {
        lock (_gate)
        {
            _icon = icon;
            _tooltip = tooltip;
        }

        Emit(new NewIconSignal());
        Emit(new NewToolTipSignal());
    }

    /// <summary>
    ///     The xdg-activation token the panel sent before its last Activate (Wayland: lets the card take the focus),
    ///     once.
    /// </summary>
    public string? TakeActivationToken()
    {
        lock (_gate)
        {
            var token = _activationToken;
            _activationToken = null;
            return token;
        }
    }

    protected override IReadOnlyList<DBusProperty> Properties()
    {
        IconBitmap? icon;
        string tooltip;
        lock (_gate)
        {
            (icon, tooltip) = (_icon, _tooltip);
        }

        IReadOnlyList<IconPixmap> pixmaps =
            icon is null ? [] : [new IconPixmap(icon.Width, icon.Height, icon.ToArgbBigEndian())];
        return
        [
            new DBusProperty("Category", "ApplicationStatus"),
            new DBusProperty("Id", "agents-tray"),
            new DBusProperty("Title", "Agents"),
            new DBusProperty("Status", "Active"),
            new DBusProperty("WindowId", 0),
            new DBusProperty("IconName", ""),
            new DBusProperty("IconPixmap", DBusVariant.Of(pixmaps)),

            // What a screen reader says for the icon; the panel reads it again on NewIcon, which Update sends.
            new DBusProperty("IconAccessibleDesc", tooltip),
            new DBusProperty("ToolTip", DBusVariant.Of(new ToolTip("", [], "Agents", tooltip))),
            new DBusProperty("ItemIsMenu", false),
            new DBusProperty("Menu", new DBusObjectPath(DBusMenu.ObjectPath))
        ];
    }

    private EmptyResponse Remember(string token)
    {
        lock (_gate)
        {
            _activationToken = token;
        }

        return EmptyResponse.Instance;
    }

    private EmptyResponse Raise(EventHandler<TrayClick>? handler, TrayClick click)
    {
        handler?.Invoke(this, click);
        return EmptyResponse.Instance;
    }

    /// <summary>Registers now if a watcher runs, and again each time one appears (the panel restarted).</summary>
    private async Task WatchHostAsync()
    {
        _hostWatch =
            await SubscribeAsync<NameOwnerChangedSignal>(
                DBusMatch.FromBus(RegisterStatusNotifierItemRequest.WatcherName), OnHostChanged);
        var watcher = await CallAsync(new NameHasOwnerRequest(RegisterStatusNotifierItemRequest.WatcherName));
        if (watcher.HasOwner)
            await RegisterAsync();
        else
            Logger.LogInformation("tray: no StatusNotifierWatcher yet; the icon appears when a panel starts one");
    }

    private void OnHostChanged(NameOwnerChangedSignal change)
    {
        if (change.NewOwner.Length > 0) _ = RegisterAsync();
    }

    /// <summary>Never throws: it also runs unawaited from the owner-change signal.</summary>
    private async Task RegisterAsync()
    {
        try
        {
            await CallAsync(new RegisterStatusNotifierItemRequest(_serviceName));
            Logger.LogInformation("tray: registered with the StatusNotifierWatcher");
        }
        catch (DBusErrorReplyException error)
        {
            Logger.LogError(error, "tray: the StatusNotifierWatcher refused the icon");
        }
        catch (Exception error) when
            (error is DBusExceptionBase or ObjectDisposedException or InvalidOperationException)
        {
            if (!_stop.IsCancellationRequested)
                Logger.LogError(error, "tray: could not register with the StatusNotifierWatcher");
        }
    }

    /// <summary>Logs once if the bus drops the connection (a normal dispose completes with no reason).</summary>
    private async Task WatchConnectionAsync(DBusConnection connection)
    {
        try
        {
            var reason = await connection.DisconnectedAsync();
            if (reason is not null && !_stop.IsCancellationRequested)
                Logger.LogError(reason, "tray: the session bus closed the connection, so the tray icon is gone");
        }
        catch (ObjectDisposedException)
        {
            // Disposed while exiting: nothing to report.
        }
    }
}