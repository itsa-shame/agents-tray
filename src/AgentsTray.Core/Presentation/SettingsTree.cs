using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Presentation;

/// <summary>A node of the settings tree: a section (a group listing its pages) or a page of settings.</summary>
public enum SettingsPageId
{
    Appearance,
    Language,
    Tiles,
    System,
    Agents,
    Subscriptions,
    Versions,
    Configurations,
    Launch,
    Folders,
    Terminal,
    TerminalApp,
    History,
    Shortcuts
}

/// <summary>
///     A node with its place in the tree: the section above it, its depth (0 = top level), and whether it is a
///     section.
/// </summary>
public sealed record SettingsNode(SettingsPageId Page, SettingsPageId? Parent, int Depth, bool IsGroup);

/// <summary>
///     The settings tree, like an IDE's: sections with pages under them, in navigation order (a section
///     before its pages). Pages the platform lacks are left out, and so is a section left without pages.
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
        new(SettingsPageId.Launch, null, true),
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