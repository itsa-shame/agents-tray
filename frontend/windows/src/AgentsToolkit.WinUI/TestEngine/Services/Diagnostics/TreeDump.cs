using AgentsToolkit.WinUI.TestEngine.Services.Diagnostics.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Ui;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.TestEngine.Services.Diagnostics;

/// <summary>
///     A window's or a control's visual tree as data: type, id, text, visible, enabled, bounds, children. With
///     <see cref="TreeDumpOptions.IdsOnly" /> it keeps only the branches that lead to identified controls (for error
///     messages). UI thread only.
/// </summary>
public static class TreeDump
{
    public static Dictionary<string, object?> Of(Window window, TreeDumpOptions options)
    {
        var roots = VisualTree.Roots(window)
            .Select(root => Node(root, options, 0))
            .OfType<Dictionary<string, object?>>()
            .ToList();
        return new Dictionary<string, object?> { ["type"] = "Window", ["title"] = window.Title, ["children"] = roots };
    }

    public static Dictionary<string, object?>? Of(DependencyObject root, TreeDumpOptions options)
    {
        return Node(root, options, 0);
    }

    private static Dictionary<string, object?>? Node(DependencyObject element, TreeDumpOptions options, int depth)
    {
        var shown = element is not UIElement { Visibility: Visibility.Collapsed };
        if (!shown && !options.IncludeHidden) return null;

        var children = depth >= options.MaxDepth
            ? []
            : VisualTree.Children(element)
                .Select(child => Node(child, options, depth + 1))
                .OfType<Dictionary<string, object?>>()
                .ToList();
        var id = VisualTree.IdOf(element);
        var identified = id.Length > 0;
        if (options.OnlyIdentified && !identified && children.Count == 0) return null;

        var node = new Dictionary<string, object?> { ["type"] = element.GetType().Name };
        if (identified) node["id"] = id;
        if (ElementProps.TextOf(element) is { Length: > 0 } text) node["text"] = text;
        if (!shown) node["visible"] = false;
        if (element is Control { IsEnabled: false }) node["enabled"] = false;
        if (!options.OnlyIdentified && ElementProps.Bounds(element) is { } bounds) node["bounds"] = bounds;
        if (children.Count > 0) node["children"] = children;
        return node;
    }
}
