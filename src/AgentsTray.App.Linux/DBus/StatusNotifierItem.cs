using System.Globalization;
using AgentsTray.Core.Design;
using AgentsTray.Core.Logging;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.DBus;

/// <summary>
/// The tray icon as a StatusNotifierItem (the freedesktop/KDE tray protocol that Waybar, KDE Plasma
/// and the GNOME AppIndicator extension host). Click = Activate, right click = the exported menu.
/// Registers again whenever the panel's StatusNotifierWatcher (re)appears.
/// </summary>
internal sealed class StatusNotifierItem : IPathMethodHandler, IAsyncDisposable
{
    public const string ObjectPath = "/StatusNotifierItem";
    private const string Interface = "org.kde.StatusNotifierItem";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string WatcherName = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";

    private readonly FileLog _log;
    private readonly DBusMenu _menu;
    private readonly CancellationTokenSource _stop = new();
    private readonly Lock _gate = new();
    private DBusConnection? _connection;
    private string _serviceName = "";
    private IconBitmap? _icon;
    private string _tooltip = "";

    public StatusNotifierItem(FileLog log, DBusMenu menu)
    {
        _log = log;
        _menu = menu;
    }

    /// <summary>Raised on a thread-pool thread.</summary>
    public event EventHandler? Activated;

    /// <summary>Raised on a thread-pool thread (hosts without dbusmenu ask for a context menu this way).</summary>
    public event EventHandler? ContextMenuRequested;

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    public async Task StartAsync()
    {
        var connection = new DBusConnection(DBusAddress.Session!);
        await connection.ConnectAsync();
        _serviceName = $"org.kde.StatusNotifierItem-{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}-1";
        connection.AddMethodHandler(this);
        connection.AddMethodHandler(_menu);
        _menu.Connection = connection;
        await connection.RequestNameAsync(_serviceName, RequestNameOptions.Default);
        _connection = connection;
        _ = Task.Run(KeepRegisteredAsync);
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

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _connection?.Dispose();
        _stop.Dispose();
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        var request = context.Request;
        if (request.InterfaceAsString == PropertiesInterface)
        {
            ReplyProperties(context, request.MemberAsString ?? "");
            return ValueTask.CompletedTask;
        }

        switch (request.MemberAsString)
        {
            case "Activate":
            case "SecondaryActivate":
                Activated?.Invoke(this, EventArgs.Empty);
                ReplyEmpty(context);
                break;
            case "ContextMenu":
                ContextMenuRequested?.Invoke(this, EventArgs.Empty);
                ReplyEmpty(context);
                break;
            case "Scroll":
                ReplyEmpty(context);
                break;
            default:
                context.ReplyUnknownMethodError();
                break;
        }

        return ValueTask.CompletedTask;
    }

    private static void ReplyEmpty(MethodContext context)
    {
        if (context.NoReplyExpected)
        {
            return;
        }

        using var writer = context.CreateReplyWriter("");
        context.Reply(writer.CreateMessage());
    }

    private async Task KeepRegisteredAsync()
    {
        var connection = _connection!;
        try
        {
            var watcher = await connection.WatchNameOwnerAsync(WatcherName);
            while (!_stop.IsCancellationRequested)
            {
                await watcher.WaitForOwnerAsync(_stop.Token);
                var owner = watcher.GetCurrentOwner();
                if (owner is null)
                {
                    continue;
                }

                await RegisterAsync(connection);
                using var changed = CancellationTokenSource.CreateLinkedTokenSource(watcher.GetOwnerChangedCancellationToken(owner), _stop.Token);
                await Task.Delay(Timeout.Infinite, changed.Token).ContinueWith(_ => { }, TaskScheduler.Default);
            }
        }
        catch (Exception error) when (error is DBusExceptionBase or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            if (!_stop.IsCancellationRequested)
            {
                _log.Error("tray: lost the StatusNotifierWatcher", error);
            }
        }
    }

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
        catch (DBusExceptionBase error)
        {
            _log.Error("tray: the StatusNotifierWatcher refused the icon", error);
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

    private void ReplyProperties(MethodContext context, string member)
    {
        IconBitmap? icon;
        string tooltip;
        lock (_gate)
        {
            (icon, tooltip) = (_icon, _tooltip);
        }

        var properties = Properties(icon, tooltip);
        if (member == "GetAll")
        {
            using var writer = context.CreateReplyWriter("a{sv}");
            var dictionary = writer.WriteDictionaryStart();
            foreach (var (name, write) in properties)
            {
                writer.WriteDictionaryEntryStart();
                writer.WriteString(name);
                write(writer);
            }

            writer.WriteDictionaryEnd(dictionary);
            context.Reply(writer.CreateMessage());
            return;
        }

        if (member == "Get")
        {
            var reader = context.Request.GetBodyReader();
            reader.ReadString();
            var property = reader.ReadString();
            var found = properties.FirstOrDefault(p => p.Name == property);
            if (found.Write is null)
            {
                context.ReplyError("org.freedesktop.DBus.Error.UnknownProperty", property);
                return;
            }

            using var writer = context.CreateReplyWriter("v");
            found.Write(writer);
            context.Reply(writer.CreateMessage());
            return;
        }

        context.ReplyUnknownMethodError();
    }

    private static List<(string Name, Action<MessageWriter> Write)> Properties(IconBitmap? icon, string tooltip) =>
    [
        ("Category", w => w.WriteVariantString("ApplicationStatus")),
        ("Id", w => w.WriteVariantString("agents-tray")),
        ("Title", w => w.WriteVariantString("Agents")),
        ("Status", w => w.WriteVariantString("Active")),
        ("WindowId", w => w.WriteVariantInt32(0)),
        ("IconName", w => w.WriteVariantString("")),
        ("IconPixmap", w =>
        {
            w.WriteSignature("a(iiay)");
            WritePixmaps(w, icon);
        }),
        ("ToolTip", w =>
        {
            w.WriteSignature("(sa(iiay)ss)");
            w.WriteStructureStart();
            w.WriteString("");
            WritePixmaps(w, null);
            w.WriteString("Agents");
            w.WriteString(tooltip);
        }),
        ("ItemIsMenu", w => w.WriteVariantBool(false)),
        ("Menu", w => w.WriteVariantObjectPath(DBusMenu.ObjectPath)),
    ];

    /// <summary>IconPixmap: ARGB32 in network byte order, one entry per size.</summary>
    private static void WritePixmaps(MessageWriter writer, IconBitmap? icon)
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
