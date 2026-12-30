using AgentsToolkit.TestEngine.Services.Diagnostics;
using AgentsToolkit.TestEngine.Services.Diagnostics.Models;
using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Ui.Models;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     Resolves a <see cref="UiTarget" /> to exactly one control: each id of the path is looked up among the
///     descendants of what the previous id found (the first among the windows' trees). Where several match and exactly
///     one of them is shown, that one is meant (a view laid out twice for two layouts, one hidden: the settings' tree and
///     tabs). Nothing found and more than one found are errors that carry the trees, so a failed locator explains
///     itself. UI thread only.
/// </summary>
public static class ElementFinder
{
    public static IVisualTreeElement Find(UiTarget target)
    {
        return FindOne(target)
               ?? throw new EngineException(RpcErrorCodes.NotFound, $"Nothing matches {target}.", Trees(target));
    }

    /// <summary>The one control the target means, or null when none matches; more than one is an error.</summary>
    public static IVisualTreeElement? FindOne(UiTarget target)
    {
        var matches = FindAll(target);
        if (matches.Count <= 1) return matches.Count == 1 ? matches[0] : null;

        var shown = matches.Where(VisualTree.IsShown).ToList();
        return shown.Count == 1
            ? shown[0]
            : throw new EngineException(RpcErrorCodes.Ambiguous,
                $"{matches.Count} controls match {target}: {string.Join("; ", matches.Select(VisualTree.PathOf))}.");
    }

    /// <summary>Every control the path reaches (no error for none or several).</summary>
    public static IReadOnlyList<IVisualTreeElement> FindAll(UiTarget target)
    {
        IReadOnlyList<IVisualTreeElement> scopes = Scopes(target.Window);
        foreach (var id in target.Path)
            scopes = scopes
                .SelectMany(scope => Matches(scope, id))
                .Distinct()
                .ToList();

        return scopes;
    }

    private static List<IVisualTreeElement> Scopes(string? windowName)
    {
        var windows = VisualTree.Windows();
        if (windowName is null) return windows.Select(item => (IVisualTreeElement)item.Window).ToList();

        var named = windows.Where(item => item.Name == windowName).Select(item => (IVisualTreeElement)item.Window)
            .ToList();
        return named.Count > 0
            ? named
            : throw new EngineException(RpcErrorCodes.NotFound,
                $"No window '{windowName}'; open: {string.Join(", ", windows.Select(item => item.Name))}.");
    }

    /// <summary>The descendants with that id; an id ending in <c>*</c> matches every id that starts with the rest (rows: <c>install:*</c>).</summary>
    private static IEnumerable<IVisualTreeElement> Matches(IVisualTreeElement scope, string id)
    {
        var prefix = id.EndsWith('*') ? id[..^1] : null;
        return VisualTree.Descendants(scope).Where(element => element is Element { AutomationId: { Length: > 0 } automationId } &&
                                                               (prefix is null
                                                                   ? automationId == id
                                                                   : automationId.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static object Trees(UiTarget target)
    {
        var windows = VisualTree.Windows()
            .Where(item => target.Window is null || item.Name == target.Window)
            .ToDictionary(item => item.Name, item => TreeDump.Of(item.Window, TreeDumpOptions.IdsOnly));
        return new { windows };
    }
}
