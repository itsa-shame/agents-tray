using AgentsToolkit.WinUI.TestEngine.Services.Diagnostics;
using AgentsToolkit.WinUI.TestEngine.Services.Diagnostics.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Ui.Models;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     Resolves a <see cref="UiTarget" /> to exactly one control: each id of the path is looked up among the descendants
///     of what the previous id found (the first among the windows' trees). Where several match and exactly one of them is
///     shown, that one is meant. Nothing found and more than one found are errors that carry the trees, so a failed
///     locator explains itself. UI thread only.
/// </summary>
public static class ElementFinder
{
    public static DependencyObject Find(UiTarget target)
    {
        return FindOne(target)
               ?? throw new EngineException(RpcErrorCodes.NotFound, $"Nothing matches {target}.", Trees(target));
    }

    /// <summary>The one control the target means, or null when none matches; more than one is an error.</summary>
    public static DependencyObject? FindOne(UiTarget target)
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
    public static IReadOnlyList<DependencyObject> FindAll(UiTarget target)
    {
        // WinUI builds what a change just showed (a page's rows) in its next layout pass; MAUI built it at once, and the
        // specs ask right after the change. A layout pass first makes the trees what the user is about to see.
        foreach (var (_, window) in VisualTree.Windows()) VisualTree.Settle(window);

        IReadOnlyList<DependencyObject>? scopes = null;
        foreach (var id in target.Path)
        {
            scopes = scopes is null
                ? Windows(target.Window).SelectMany(VisualTree.Descendants).Where(element => Matches(element, id)).ToList()
                : scopes.SelectMany(VisualTree.Descendants).Where(element => Matches(element, id)).Distinct().ToList();
        }

        return scopes ?? [];
    }

    private static IReadOnlyList<Window> Windows(string? windowName)
    {
        var windows = VisualTree.Windows();
        if (windowName is null) return windows.Select(item => item.Window).ToList();

        var named = windows.Where(item => item.Name == windowName).Select(item => item.Window).ToList();
        return named.Count > 0
            ? named
            : throw new EngineException(RpcErrorCodes.NotFound,
                $"No window '{windowName}'; open: {string.Join(", ", windows.Select(item => item.Name))}.");
    }

    /// <summary>An id ending in <c>*</c> matches every id that starts with the rest (rows: <c>install:*</c>).</summary>
    private static bool Matches(DependencyObject element, string id)
    {
        var automationId = VisualTree.IdOf(element);
        if (automationId.Length == 0) return false;

        return id.EndsWith('*')
            ? automationId.StartsWith(id[..^1], StringComparison.Ordinal)
            : automationId == id;
    }

    private static object Trees(UiTarget target)
    {
        var windows = VisualTree.Windows()
            .Where(item => target.Window is null || item.Name == target.Window)
            .ToDictionary(item => item.Name, item => TreeDump.Of(item.Window, TreeDumpOptions.IdsOnly));
        return new { windows };
    }
}
