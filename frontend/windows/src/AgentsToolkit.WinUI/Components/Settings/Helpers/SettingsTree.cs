using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>
///     The settings tree, like an IDE's: sections with pages under them, in navigation order (a section
///     before its pages). A page with settings of its own can have pages under it too (Machines). Pages the
///     platform lacks are left out, and so is a section left without pages.
/// </summary>
public static class SettingsTree
{
    private static readonly Definition[] Definitions =
    [
        new(SettingsPageId.Appearance, null, true),
        new(SettingsPageId.Language, SettingsPageId.Appearance, false),
        new(SettingsPageId.Tiles, SettingsPageId.Appearance, false),
        new(SettingsPageId.System, SettingsPageId.Appearance, false),
        new(SettingsPageId.Agents, null, true),
        new(SettingsPageId.Subscriptions, SettingsPageId.Agents, false),
        new(SettingsPageId.Versions, SettingsPageId.Agents, false),
        new(SettingsPageId.Configurations, SettingsPageId.Agents, false),
        new(SettingsPageId.Telemetry, SettingsPageId.Agents, false),
        new(SettingsPageId.Memory, SettingsPageId.Agents, false),
        new(SettingsPageId.Toolkit, SettingsPageId.Agents, false),
        new(SettingsPageId.Mcp, SettingsPageId.Agents, false),
        new(SettingsPageId.Machines, null, false),
        new(SettingsPageId.FolderSync, SettingsPageId.Machines, false),
        new(SettingsPageId.Mutagen, SettingsPageId.Machines, false),
        new(SettingsPageId.Launch, null, true),
        new(SettingsPageId.Method, SettingsPageId.Launch, false),
        new(SettingsPageId.Folders, SettingsPageId.Launch, false),
        new(SettingsPageId.Terminal, SettingsPageId.Launch, false),
        new(SettingsPageId.TerminalApp, SettingsPageId.Launch, false),
        new(SettingsPageId.History, null, false),
        new(SettingsPageId.Shortcuts, null, false)
    ];

    /// <param name="terminal">The terminal page the platform has, if any.</param>
    /// <param name="shortcuts">The keyboard shortcuts page (where the platform has global shortcuts).</param>
    public static IReadOnlyList<SettingsNode> For(TerminalSetting terminal, bool shortcuts)
    {
        var available = Definitions
            .Where(definition => definition.Page switch
            {
                SettingsPageId.Terminal => terminal == TerminalSetting.WindowsTerminal,
                SettingsPageId.TerminalApp => terminal == TerminalSetting.Emulator,
                SettingsPageId.Shortcuts => shortcuts,
                _ => true
            })
            .ToList();
        return available
            .Where(definition => !definition.IsGroup || available.Any(child => child.Parent == definition.Page))
            .Select(definition =>
                new SettingsNode(definition.Page, definition.Parent, DepthOf(definition), definition.IsGroup))
            .ToList();
    }

    /// <summary>
    ///     The sections above <paramref name="page" /> and the page itself, top first (the breadcrumbs); empty when
    ///     absent.
    /// </summary>
    public static IReadOnlyList<SettingsPageId> Path(IReadOnlyList<SettingsNode> nodes, SettingsPageId page)
    {
        return Find(nodes, page) is null ? [] : [.. Ancestors(nodes, page).Reverse(), page];
    }

    /// <summary>The sections above <paramref name="page" />, its parent first.</summary>
    public static IReadOnlyList<SettingsPageId> Ancestors(IReadOnlyList<SettingsNode> nodes, SettingsPageId page)
    {
        var ancestors = new List<SettingsPageId>();
        for (var parent = Find(nodes, page)?.Parent; parent is { } id; parent = Find(nodes, id)?.Parent)
            ancestors.Add(id);

        return ancestors;
    }

    /// <summary>Whether pages are listed under <paramref name="page" />: its row opens and closes them.</summary>
    public static bool HasPages(IReadOnlyList<SettingsNode> nodes, SettingsPageId page)
    {
        return nodes.Any(node => node.Parent == page);
    }

    /// <summary>The pages right under a section, in navigation order.</summary>
    public static IReadOnlyList<SettingsPageId> Children(IReadOnlyList<SettingsNode> nodes, SettingsPageId page)
    {
        return nodes.Where(node => node.Parent == page).Select(node => node.Page).ToList();
    }

    /// <summary>The page the settings open on: the first one with settings of its own.</summary>
    public static SettingsPageId FirstPage(IReadOnlyList<SettingsNode> nodes)
    {
        return nodes.FirstOrDefault(node => !node.IsGroup)?.Page ?? SettingsPageId.Subscriptions;
    }

    public static SettingsNode? Find(IReadOnlyList<SettingsNode> nodes, SettingsPageId page)
    {
        return nodes.FirstOrDefault(node => node.Page == page);
    }

    private static int DepthOf(Definition definition)
    {
        var depth = 0;
        for (var parent = definition.Parent;
             parent is { } id;
             parent = Definitions.First(d => d.Page == id).Parent) depth++;

        return depth;
    }

    private sealed record Definition(SettingsPageId Page, SettingsPageId? Parent, bool IsGroup);
}