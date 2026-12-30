using AgentsToolkit.TestEngine.Services.Diagnostics.Models;
using AgentsToolkit.TestEngine.Services.Ui;

namespace AgentsToolkit.TestEngine.Services.Diagnostics;

/// <summary>
///     A window's or a control's visual tree as data: type, id, text, visible, enabled, bounds, children. With
///     <see cref="TreeDumpOptions.IdsOnly" /> it keeps only the branches that lead to identified controls (for error messages).
///     UI thread only.
/// </summary>
public static class TreeDump
{
    public static Dictionary<string, object?>? Of(IVisualTreeElement root, TreeDumpOptions options)
    {
        return Node(root, options, 0);
    }

    private static Dictionary<string, object?>? Node(IVisualTreeElement element, TreeDumpOptions options, int depth)
    {
        var shown = element is not VisualElement { IsVisible: false };
        if (!shown && !options.IncludeHidden) return null;

        var children = depth >= options.MaxDepth
            ? []
            : VisualTree.Children(element)
                .Select(child => Node(child, options, depth + 1))
                .OfType<Dictionary<string, object?>>()
                .ToList();
        var id = (element as Element)?.AutomationId;
        var identified = !string.IsNullOrEmpty(id);
        if (options.OnlyIdentified && !identified && children.Count == 0) return null;

        var node = new Dictionary<string, object?> { ["type"] = element.GetType().Name };
        if (identified) node["id"] = id;
        if (ReadText(element) is { Length: > 0 } text) node["text"] = text;
        if (!shown) node["visible"] = false;
        if (element is VisualElement { IsEnabled: false }) node["enabled"] = false;
        if (!options.OnlyIdentified && ElementProps.Bounds(element) is { } bounds) node["bounds"] = bounds;
        if (children.Count > 0) node["children"] = children;
        return node;
    }

    private static string? ReadText(IVisualTreeElement element)
    {
        return element switch
        {
            Label label => label.Text,
            InputView input => input.Text,
            _ => element.GetType().GetProperty("Text")?.GetValue(element) as string
        };
    }
}
