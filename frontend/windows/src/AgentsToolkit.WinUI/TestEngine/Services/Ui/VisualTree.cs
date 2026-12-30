using System.Runtime.InteropServices;
using AgentsToolkit.WinUI.Common.Shell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     Walks WinUI's visual tree: a window's content and, beside it, what is open over it (menus, a select's list,
///     tooltips, dialogs), which WinUI keeps in popups of the same XAML root. Windows come from the app's registry
///     (<see cref="OpenWindows" />) with the names the locators use. UI thread only.
/// </summary>
public static class VisualTree
{
    public static IReadOnlyList<(string Name, Window Window)> Windows()
    {
        return OpenWindows.All;
    }

    public static string WindowName(Window window)
    {
        return OpenWindows.All.FirstOrDefault(entry => ReferenceEquals(entry.Window, window)).Name ?? "window";
    }

    /// <summary>Runs the window's pending layout now, so the controls a change just showed exist.</summary>
    public static void Settle(Window window)
    {
        try
        {
            window.Content?.UpdateLayout();
        }
        catch (COMException)
        {
            // The window is closing: nothing of it to find.
        }
    }

    /// <summary>The window's outer size in device-independent units (the title bar included, as MAUI reported it).</summary>
    public static (double Width, double Height) OuterSize(Window window)
    {
        var scale = window.Content?.XamlRoot?.RasterizationScale ?? 1;
        var size = window.AppWindow.Size;
        return (Math.Round(size.Width / scale), Math.Round(size.Height / scale));
    }

    /// <summary>The roots of a window's trees: its content, then each open popup's child.</summary>
    public static IEnumerable<DependencyObject> Roots(Window window)
    {
        if (window.Content is not UIElement content) yield break;

        yield return content;
        if (content.XamlRoot is not { } root) yield break;

        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root))
            if (popup.Child is { } child)
                yield return child;
    }

    public static IEnumerable<DependencyObject> Children(DependencyObject element)
    {
        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++) yield return VisualTreeHelper.GetChild(element, i);
    }

    /// <summary>Every element of a window, depth first, in visual order.</summary>
    public static IEnumerable<DependencyObject> Descendants(Window window)
    {
        foreach (var root in Roots(window))
        {
            yield return root;
            foreach (var element in Descendants(root)) yield return element;
        }
    }

    /// <summary>The element's descendants, depth first, in visual order; the element itself not included.</summary>
    public static IEnumerable<DependencyObject> Descendants(DependencyObject element)
    {
        var stack = new Stack<DependencyObject>(Children(element).Reverse());
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;
            foreach (var child in Children(current).Reverse()) stack.Push(child);
        }
    }

    /// <summary>The visual parent, or for a popup's child the popup (its logical parent).</summary>
    public static DependencyObject? Parent(DependencyObject element)
    {
        return VisualTreeHelper.GetParent(element) ?? (element as FrameworkElement)?.Parent;
    }

    /// <summary>The window whose XAML root the element is in.</summary>
    public static Window? WindowOf(DependencyObject element)
    {
        var root = (element as UIElement)?.XamlRoot;
        return root is null
            ? null
            : OpenWindows.All.FirstOrDefault(entry => ReferenceEquals((entry.Window.Content as UIElement)?.XamlRoot, root))
                .Window;
    }

    public static string IdOf(DependencyObject element)
    {
        return AutomationProperties.GetAutomationId(element);
    }

    /// <summary>The AutomationId path from the window to the element: the ids of the element and its identified ancestors.</summary>
    public static string PathOf(DependencyObject element)
    {
        var ids = new List<string>();
        for (var current = element; current is not null; current = Parent(current))
            if (IdOf(current) is { Length: > 0 } id)
                ids.Add(id);

        ids.Reverse();
        return string.Join(" > ", ids);
    }

    /// <summary>Visible: neither the element nor any ancestor is collapsed (a hidden card's controls count as shown, as before).</summary>
    public static bool IsShown(DependencyObject element)
    {
        for (var current = element; current is not null; current = Parent(current))
            if (current is UIElement { Visibility: Visibility.Collapsed })
                return false;

        return true;
    }
}
