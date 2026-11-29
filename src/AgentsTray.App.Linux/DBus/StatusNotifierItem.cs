using System.Globalization;
using AgentsTray.Core.Design;
using AgentsTray.Core.Logging;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.DBus;

/// <summary>Where a click on the tray icon was, in screen coordinates; (0, 0) when the panel does not say.</summary>
internal readonly record struct TrayClick(int X, int Y)
{
    public bool IsKnown => X != 0 || Y != 0;
}

/// <summary>
/// The tray icon as a StatusNotifierItem (the freedesktop/KDE tray protocol that Waybar, KDE Plasma
/// and the GNOME AppIndicator extension host). Click = Activate, right click = the exported menu.
/// Registers again whenever the panel's StatusNotifierWatcher (re)appears.
/// </summary>
internal sealed class StatusNotifierItem : IPathMethodHandler, IDisposable
{
    public const string ObjectPath = "/StatusNotifierItem";
    private const string Interface = "org.kde.StatusNotifierItem";
    private const string WatcherName = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";
    private const string BusName = "org.freedesktop.DBus";
    private const string BusPath = "/org/freedesktop/DBus";

    private readonly FileLog _log;
    private readonly DBusMenu _menu;
    private readonly CancellationTokenSource _stop = new();
    private readonly Lock _gate = new();
    private DBusConnection? _connection;
    private IDisposable? _hostWatch;
    private string _serviceName = "";
    private IconBitmap? _icon;
    private string _tooltip = "";
    private string? _activationToken;

    /// <summary>org.kde.StatusNotifierItem as this item implements it (KDE's specification plus ProvideXdgActivationToken).</summary>
    private static readonly ReadOnlyMemory<byte> InterfaceXml = """
        <interface name="org.kde.StatusNotifierItem">
          <property name="Category" type="s" access="read"/>
          <property name="Id" type="s" access="read"/>
          <property name="Title" type="s" access="read"/>
          <property name="Status" type="s" access="read"/>
          <property name="WindowId" type="i" access="read"/>
          <property name="IconName" type="s" access="read"/>
          <property name="IconPixmap" type="a(iiay)" access="read"/>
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

    public StatusNotifierItem(FileLog log, DBusMenu menu)
    {
        _log = log;
        _menu = menu;
    }

    /// <summary>Raised on a thread-pool thread, with where the panel says the click was ((0, 0) when it does not say).</summary>
    public event EventHandler<TrayClick>? Activated;

    /// <summary>Raised on a thread-pool thread (hosts without dbusmenu ask for a context menu this way), with the click's position.</summary>
    public event EventHandler<TrayClick>? ContextMenuRequested;

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    /// <summary>Connects to the session bus, exports the item and the menu, and registers with the watcher once there is one.</summary>
    public async Task StartAsync(string busAddress)
    {
        var connection = new DBusConnection(busAddress);
        await connection.ConnectAsync();
        _serviceName = $"org.kde.StatusNotifierItem-{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}-1";
        connection.AddMethodHandler(this);
        connection.AddMethodHandler(_menu);
        _menu.Connection = connection;
        await connection.RequestNameAsync(_serviceName, RequestNameOptions.Default);
        _connection = connection;
        _ = WatchConnectionAsync(connection);
        await WatchHostAsync(connection);
    }

    public void Update(IconBitmap icon, string tooltip)
    {
        lock (_gate)
        {
            _icon = icon;
            _tooltip = tooltip;
        }

        Signal("NewIcon");
        Signal("NewToolTip");
    }

    /// <summary>Synchronous: the shell disposes it on the UI thread while the app exits.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        _hostWatch?.Dispose();
        _connection?.Dispose();
        _stop.Dispose();
    }

    /// <summary>The (x, y) arguments of Activate and ContextMenu: screen coordinates of the click.</summary>
    private static TrayClick ReadClick(Message request)
    {
        var reader = request.GetBodyReader();
        return new TrayClick(reader.ReadInt32(), reader.ReadInt32());
    }

    /// <summary>The xdg-activation token the panel sent before its last Activate (Wayland: lets the card take the focus), once.</summary>
    public string? TakeActivationToken()
    {
        lock (_gate)
        {
            var token = _activationToken;
            _activationToken = null;
            return token;
        }
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        var request = context.Request;
        if (context.IsDBusIntrospectRequest)
        {
            // The GNOME AppIndicator extension reads the methods from here: without Activate it never activates.
            context.ReplyIntrospectXml([IntrospectionXml.DBusProperties, InterfaceXml]);
            return ValueTask.CompletedTask;
        }

        if (request.InterfaceAsString == DBusValues.PropertiesInterface)
        {
            DBusValues.ReplyProperties(context, Properties());
            return ValueTask.CompletedTask;
        }

        switch (request.MemberAsString)
        {
            case "ProvideXdgActivationToken":
                var token = request.GetBodyReader().ReadString();
                lock (_gate)
                {
                    _activationToken = token;
                }

                DBusValues.Reply(context, null);
                break;
            case "Activate":
            case "SecondaryActivate":
                Activated?.Invoke(this, ReadClick(request));
                DBusValues.Reply(context, null);
                break;
            case "ContextMenu":
                ContextMenuRequested?.Invoke(this, ReadClick(request));
                DBusValues.Reply(context, null);
                break;
            case "Scroll":
                DBusValues.Reply(context, null);
                break;
            default:
                context.ReplyUnknownMethodError();
                break;
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Registers now if a watcher runs, and again each time one appears (the panel restarted). Follows the
    /// bus's NameOwnerChanged signal itself: Tmds' NameOwnerWatcher.GetOwnerChangedCancellationToken leaves a
    /// task that faults unobserved when the connection closes.
    /// </summary>
    private async Task WatchHostAsync(DBusConnection connection)
    {
        var rule = new MatchRule
        {
            Type = MessageType.Signal,
            Sender = BusName,
            Path = BusPath,
            Interface = BusName,
            Member = "NameOwnerChanged",
            Arg0 = WatcherName,
        };
        _hostWatch = await connection.AddMatchAsync(rule, static (message, _) => ReadNewOwner(message), OnHostChanged, emitOnCapturedContext: false);
        if (await HasOwnerAsync(connection, WatcherName))
        {
            await RegisterAsync(connection);
        }
        else
        {
            _log.Info("tray: no StatusNotifierWatcher yet; the icon appears when a panel starts one");
        }
    }

    private void OnHostChanged(Notification<string> change)
    {
        if (change.HasValue && change.Value.Length > 0 && _connection is { } connection)
        {
            _ = RegisterAsync(connection);
        }
    }

    /// <summary>NameOwnerChanged (name, old owner, new owner): the new owner, empty when the name went away.</summary>
    private static string ReadNewOwner(Message message)
    {
        var reader = message.GetBodyReader();
        reader.ReadString();
        reader.ReadString();
        return reader.ReadString();
    }

    private static async Task<bool> HasOwnerAsync(DBusConnection connection, string name)
    {
        MessageBuffer message;
        using (var writer = connection.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(BusName, BusPath, BusName, "NameHasOwner", "s", MessageFlags.None);
            writer.WriteString(name);
            message = writer.CreateMessage();
        }

        return await connection.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadBool());
    }

    /// <summary>Never throws: it also runs unawaited from the owner-change signal.</summary>
    private async Task RegisterAsync(DBusConnection connection)
    {
        try
        {
            MessageBuffer message;
            using (var writer = connection.GetMessageWriter())
            {
                writer.WriteMethodCallHeader(WatcherName, WatcherPath, WatcherName, "RegisterStatusNotifierItem", "s", MessageFlags.None);
                writer.WriteString(_serviceName);
                message = writer.CreateMessage();
            }

            await connection.CallMethodAsync(message);
            _log.Info("tray: registered with the StatusNotifierWatcher");
        }
        catch (DBusErrorReplyException error)
        {
            _log.Error("tray: the StatusNotifierWatcher refused the icon", error);
        }
        catch (Exception error) when (error is DBusExceptionBase or ObjectDisposedException or InvalidOperationException)
        {
            if (!_stop.IsCancellationRequested)
            {
                _log.Error("tray: could not register with the StatusNotifierWatcher", error);
            }
        }
    }

    /// <summary>Logs once if the bus drops the connection (a normal dispose completes with no reason).</summary>
    private async Task WatchConnectionAsync(DBusConnection connection)
    {
        try
        {
            var reason = await connection.DisconnectedAsync();
            if (reason is not null && !_stop.IsCancellationRequested)
            {
                _log.Error("tray: the session bus closed the connection, so the tray icon is gone", reason);
            }
        }
        catch (ObjectDisposedException)
        {
            // Disposed while exiting: nothing to report.
        }
    }

    private void Signal(string name)
    {
        if (_connection is not { } connection)
        {
            return;
        }

        using var writer = connection.GetMessageWriter();
        writer.WriteSignalHeader(null, ObjectPath, Interface, name, null);
        connection.TrySendMessage(writer.CreateMessage());
    }

    private List<DBusProperty> Properties()
    {
        IconBitmap? icon;
        string tooltip;
        lock (_gate)
        {
            (icon, tooltip) = (_icon, _tooltip);
        }

        return
        [
            new("Category", (ref MessageWriter w) => w.WriteVariantString("ApplicationStatus")),
            new("Id", (ref MessageWriter w) => w.WriteVariantString("agents-tray")),
            new("Title", (ref MessageWriter w) => w.WriteVariantString("Agents")),
            new("Status", (ref MessageWriter w) => w.WriteVariantString("Active")),
            new("WindowId", (ref MessageWriter w) => w.WriteVariantInt32(0)),
            new("IconName", (ref MessageWriter w) => w.WriteVariantString("")),
            new("IconPixmap", (ref MessageWriter w) =>
            {
                w.WriteSignature("a(iiay)");
                WritePixmaps(ref w, icon);
            }),
            new("ToolTip", (ref MessageWriter w) =>
            {
                w.WriteSignature("(sa(iiay)ss)");
                w.WriteStructureStart();
                w.WriteString("");
                WritePixmaps(ref w, null);
                w.WriteString("Agents");
                w.WriteString(tooltip);
            }),
            new("ItemIsMenu", (ref MessageWriter w) => w.WriteVariantBool(false)),
            new("Menu", (ref MessageWriter w) => w.WriteVariantObjectPath(DBusMenu.ObjectPath)),
        ];
    }

    /// <summary>IconPixmap: ARGB32 in network byte order, one entry per size.</summary>
    private static void WritePixmaps(ref MessageWriter writer, IconBitmap? icon)
    {
        var array = writer.WriteArrayStart(DBusType.Struct);
        if (icon is not null)
        {
            writer.WriteStructureStart();
            writer.WriteInt32(icon.Width);
            writer.WriteInt32(icon.Height);
            writer.WriteArray(icon.ToArgbBigEndian());
        }

        writer.WriteArrayEnd(array);
    }
}
