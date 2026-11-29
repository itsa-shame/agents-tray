using AgentsTray.UI.Platform;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.DBus;

/// <summary>
/// The tray menu exported as com.canonical.dbusmenu: the panel (Waybar, Plasma, the GNOME
/// AppIndicator extension) draws it and reports clicks back. Item 0 is the root.
/// <para>
/// An item's id stands for one item with one set of properties (<see cref="KeyOf"/>), never another: GNOME's
/// AppIndicator extension merges an updated layout into the items it has by id and keeps properties the new item no
/// longer has, so ids numbered afresh on every rebuild turned a separator into "Language ›" and gave "Add subscription…"
/// the language's check mark. The menu is rebuilt when the root is about to show, not for a submenu: a rebuild while a
/// submenu opened recreated the items and closed it again.
/// </para>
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
    private readonly Dictionary<string, int> _idsByKey = [];
    private int _nextId = 1;
    private string _shape = "";
    private IReadOnlyList<Node> _root = [];
    private Dictionary<int, Node> _byId = [];
    private uint _revision = 1;

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    public DBusConnection? Connection { get; set; }

    /// <summary>Replaces the menu (its commands always, for their current state) and tells the panel when its layout changed.</summary>
    public void Update(IReadOnlyList<MenuEntry> entries)
    {
        uint revision;
        lock (_gate)
        {
            var byId = new Dictionary<int, Node>();
            var root = Flatten(entries, "", byId);
            var shape = Shape(root);
            _root = root;
            _byId = byId;
            if (shape == _shape)
            {
                return;
            }

            _shape = shape;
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
                var updated = request.GetBodyReader().ReadInt32() == 0 && await RefreshAsync();
                DBusValues.Reply(context, "b", (ref MessageWriter writer) => writer.WriteBool(updated));
                break;
            case "AboutToShowGroup":
                var ids = request.GetBodyReader().ReadArrayOfInt32();
                int[] needUpdate = ids.Contains(0) && await RefreshAsync() ? [0] : [];
                DBusValues.Reply(context, "aiai", (ref MessageWriter writer) =>
                {
                    writer.WriteArray(needUpdate);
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

    /// <summary>Asks the controller for a fresh menu; true when its layout changed.</summary>
    private async Task<bool> RefreshAsync()
    {
        uint before;
        lock (_gate)
        {
            before = _revision;
        }

        await refresh();
        lock (_gate)
        {
            return _revision != before;
        }
    }

    /// <summary>The entries as nodes; an entry keeps the id of its key, a new key gets a new id (under the gate).</summary>
    private IReadOnlyList<Node> Flatten(IReadOnlyList<MenuEntry> entries, string parentKey, Dictionary<int, Node> byId)
    {
        var nodes = new List<Node>();
        var seen = new Dictionary<string, int>();
        foreach (var entry in entries)
        {
            var key = parentKey + "/" + KeyOf(entry);
            var repeat = seen.GetValueOrDefault(key);
            seen[key] = repeat + 1;
            if (repeat > 0)
            {
                key += "#" + repeat;
            }

            if (!_idsByKey.TryGetValue(key, out var id))
            {
                id = _nextId++;
                _idsByKey[key] = id;
            }

            var node = entry switch
            {
                SubMenu sub => new Node(id, entry, Flatten(sub.Items, key, byId)),
                _ => new Node(id, entry, []),
            };
            byId[id] = node;
            nodes.Add(node);
        }

        return nodes;
    }

    /// <summary>Everything an item's properties come from: one key, one id, one set of properties.</summary>
    private static string KeyOf(MenuEntry entry) => entry switch
    {
        MenuSeparator => "-",
        SubMenu sub => "submenu:" + sub.Text,
        MenuCommand command => $"command:{(command.IsChecked ? 1 : 0)}{(command.IsEnabled ? 1 : 0)}:{command.Text}",
        _ => "?",
    };

    /// <summary>The layout as ids in order with their children; equal shapes need no LayoutUpdated.</summary>
    private static string Shape(IReadOnlyList<Node> nodes) =>
        string.Join(",", nodes.Select(node => node.Children.Count == 0 ? $"{node.Id}" : $"{node.Id}({Shape(node.Children)})"));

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
