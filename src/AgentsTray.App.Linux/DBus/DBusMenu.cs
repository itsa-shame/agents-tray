using AgentsTray.UI.Platform;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.DBus;

/// <summary>
/// The tray menu exported as com.canonical.dbusmenu: the panel (Waybar, Plasma, the GNOME
/// AppIndicator extension) draws it and reports clicks back. Item 0 is the root.
/// </summary>
internal sealed class DBusMenu(Func<Action, Task> onUiThread, Func<Task> refresh) : IPathMethodHandler
{
    public const string ObjectPath = "/MenuBar";
    private const string Interface = "com.canonical.dbusmenu";

    private static readonly DBusProperty[] MenuProperties =
    [
        new("Version", (ref MessageWriter w) => w.WriteVariantUInt32(3)),
        new("TextDirection", (ref MessageWriter w) => w.WriteVariantString("ltr")),
        new("Status", (ref MessageWriter w) => w.WriteVariantString("normal")),
        new("IconThemePath", (ref MessageWriter w) =>
        {
            w.WriteSignature("as");
            w.WriteArray(Array.Empty<string>());
        }),
    ];

    private readonly Lock _gate = new();
    private IReadOnlyList<Node> _root = [];
    private Dictionary<int, Node> _byId = [];
    private uint _revision = 1;

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    public DBusConnection? Connection { get; set; }

    /// <summary>Replaces the menu and tells the panel its layout changed.</summary>
    public void Update(IReadOnlyList<MenuEntry> entries)
    {
        uint revision;
        lock (_gate)
        {
            var byId = new Dictionary<int, Node>();
            var nextId = 1;
            _root = Flatten(entries, byId, ref nextId);
            _byId = byId;
            revision = ++_revision;
        }

        if (Connection is { } connection)
        {
            using var writer = connection.GetMessageWriter();
            writer.WriteSignalHeader(null, ObjectPath, Interface, "LayoutUpdated", "ui");
            writer.WriteUInt32(revision);
            writer.WriteInt32(0);
            connection.TrySendMessage(writer.CreateMessage());
        }
    }

    public async ValueTask HandleMethodAsync(MethodContext context)
    {
        var request = context.Request;
        if (request.InterfaceAsString == DBusValues.PropertiesInterface)
        {
            DBusValues.ReplyProperties(context, MenuProperties);
            return;
        }

        switch (request.MemberAsString ?? "")
        {
            case "GetLayout":
                ReplyLayout(context);
                break;
            case "GetGroupProperties":
                ReplyGroupProperties(context);
                break;
            case "Event":
                OnEvent(context);
                break;
            case "EventGroup":
                OnEventGroup(context);
                break;
            case "AboutToShow":
                await refresh();
                DBusValues.Reply(context, "b", (ref MessageWriter writer) => writer.WriteBool(true));
                break;
            case "AboutToShowGroup":
                await refresh();
                DBusValues.Reply(context, "aiai", (ref MessageWriter writer) =>
                {
                    writer.WriteArray(Array.Empty<int>());
                    writer.WriteArray(Array.Empty<int>());
                });
                break;
            case "GetProperty":
                context.ReplyError("com.canonical.dbusmenu.Error", "Not supported");
                break;
            default:
                context.ReplyUnknownMethodError();
                break;
        }
    }

    private static IReadOnlyList<Node> Flatten(IReadOnlyList<MenuEntry> entries, Dictionary<int, Node> byId, ref int nextId)
    {
        var nodes = new List<Node>();
        foreach (var entry in entries)
        {
            var id = nextId++;
            var node = entry switch
            {
                SubMenu sub => new Node(id, entry, Flatten(sub.Items, byId, ref nextId)),
                _ => new Node(id, entry, []),
            };
            byId[id] = node;
            nodes.Add(node);
        }

        return nodes;
    }

    private void ReplyLayout(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var parentId = reader.ReadInt32();
        IReadOnlyList<Node> root;
        Dictionary<int, Node> byId;
        uint revision;
        lock (_gate)
        {
            (root, byId, revision) = (_root, _byId, _revision);
        }

        DBusValues.Reply(context, "u(ia{sv}av)", (ref MessageWriter writer) =>
        {
            writer.WriteUInt32(revision);
            if (parentId != 0 && byId.TryGetValue(parentId, out var parent))
            {
                WriteNode(ref writer, parent.Id, Properties(parent), parent.Children);
            }
            else
            {
                WriteNode(ref writer, 0, [new("children-display", (ref MessageWriter w) => w.WriteVariantString("submenu"))], root);
            }
        });
    }

    private void ReplyGroupProperties(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var ids = reader.ReadArrayOfInt32();
        Dictionary<int, Node> byId;
        lock (_gate)
        {
            byId = _byId;
        }

        DBusValues.Reply(context, "a(ia{sv})", (ref MessageWriter writer) =>
        {
            var array = writer.WriteArrayStart(DBusType.Struct);
            foreach (var id in ids)
            {
                if (byId.TryGetValue(id, out var node))
                {
                    writer.WriteStructureStart();
                    writer.WriteInt32(id);
                    DBusValues.WriteDictionary(ref writer, Properties(node));
                }
            }

            writer.WriteArrayEnd(array);
        });
    }

    private void OnEvent(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var id = reader.ReadInt32();
        var eventId = reader.ReadString();
        Run(id, eventId);
        DBusValues.Reply(context, null);
    }

    private void OnEventGroup(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var id = reader.ReadInt32();
            var eventId = reader.ReadString();
            reader.ReadVariantValue();
            reader.ReadUInt32();
            Run(id, eventId);
        }

        DBusValues.Reply(context, "ai", (ref MessageWriter writer) => writer.WriteArray(Array.Empty<int>()));
    }

    private void Run(int id, string eventId)
    {
        Node? node;
        lock (_gate)
        {
            _byId.TryGetValue(id, out node);
        }

        if (eventId == "clicked" && node?.Entry is MenuCommand { IsEnabled: true } command)
        {
            _ = onUiThread(command.Run);
        }
    }

    private static List<DBusProperty> Properties(Node node)
    {
        var properties = BaseProperties(node);
        if (node.Entry is MenuCommand { IsEnabled: false })
        {
            properties.Add(new("enabled", (ref MessageWriter w) => w.WriteVariantBool(false)));
        }

        return properties;
    }

    private static List<DBusProperty> BaseProperties(Node node) => node.Entry switch
    {
        MenuSeparator => [new("type", (ref MessageWriter w) => w.WriteVariantString("separator"))],
        SubMenu sub =>
        [
            new("label", (ref MessageWriter w) => w.WriteVariantString(Escape(sub.Text))),
            new("children-display", (ref MessageWriter w) => w.WriteVariantString("submenu")),
        ],
        MenuCommand { IsChecked: true } command =>
        [
            new("label", (ref MessageWriter w) => w.WriteVariantString(Escape(command.Text))),
            new("toggle-type", (ref MessageWriter w) => w.WriteVariantString("checkmark")),
            new("toggle-state", (ref MessageWriter w) => w.WriteVariantInt32(1)),
        ],
        MenuCommand command => [new("label", (ref MessageWriter w) => w.WriteVariantString(Escape(command.Text)))],
        _ => [],
    };

    /// <summary>dbusmenu labels use '_' for access keys; folder names keep theirs.</summary>
    private static string Escape(string text) => text.Replace("_", "__", StringComparison.Ordinal);

    /// <summary>(ia{sv}av): id, properties, then each child as a variant of the same structure.</summary>
    private static void WriteNode(ref MessageWriter writer, int id, IReadOnlyList<DBusProperty> properties, IReadOnlyList<Node> children)
    {
        writer.WriteStructureStart();
        writer.WriteInt32(id);
        DBusValues.WriteDictionary(ref writer, properties);
        var array = writer.WriteArrayStart(DBusType.Variant);
        foreach (var child in children)
        {
            writer.WriteSignature("(ia{sv}av)");
            WriteNode(ref writer, child.Id, Properties(child), child.Children);
        }

        writer.WriteArrayEnd(array);
    }

    private sealed record Node(int Id, MenuEntry Entry, IReadOnlyList<Node> Children);
}
