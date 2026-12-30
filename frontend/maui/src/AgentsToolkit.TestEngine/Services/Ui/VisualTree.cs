using System.Runtime.CompilerServices;
using System.Text;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     Walks MAUI's visual tree, the same on every head: a window's page, its layouts' children, a content view's
///     content, a border's or a scroll view's content. UI thread only.
/// </summary>
public static class VisualTree
{
    /// <summary>
    ///     Windows the system closed while MAUI keeps them in <see cref="Application.Windows" /> (Mac Catalyst raises no
    ///     Destroying for a panel window closed by performClose:); gone for the user, so gone for locators too.
    /// </summary>
    private static readonly ConditionalWeakTable<Window, object> Closed = new();

    /// <summary>The application's open windows with their names (<see cref="WindowName" />).</summary>
    public static IReadOnlyList<(string Name, Window Window)> Windows()
    {
        var app = Application.Current;
        return app is null
            ? []
            : app.Windows.Where(window => !Closed.TryGetValue(window, out _))
                .Select(window => (WindowName(window), window)).ToList();
    }

    /// <summary>The system closed <paramref name="window" />; MAUI may still list it.</summary>
    public static void MarkClosed(Window window)
    {
        Closed.AddOrUpdate(window, window);
    }

    /// <summary><paramref name="window" /> is shown (again).</summary>
    public static void MarkShown(Window window)
    {
        Closed.Remove(window);
    }

    /// <summary>
    ///     A window's name for locators: its page's AutomationId, or the page's type without "Page", in kebab case
    ///     (<c>CardPage</c> → <c>card</c>).
    /// </summary>
    public static string WindowName(Window window)
    {
        if (window.Page is not { } page) return "window";
        if (!string.IsNullOrEmpty(page.AutomationId)) return page.AutomationId;

        var name = page.GetType().Name;
        if (name.EndsWith("Page", StringComparison.Ordinal) && name.Length > 4) name = name[..^4];
        return Kebab(name);
    }

    public static IEnumerable<IVisualTreeElement> Children(IVisualTreeElement element)
    {
        return element.GetVisualChildren();
    }

    /// <summary>The element's descendants, depth first, in visual order; the element itself not included.</summary>
    public static IEnumerable<IVisualTreeElement> Descendants(IVisualTreeElement element)
    {
        var stack = new Stack<IVisualTreeElement>(Children(element).Reverse());
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;
            foreach (var child in Children(current).Reverse()) stack.Push(child);
        }
    }

    /// <summary>The window an element is in, through its visual parents.</summary>
    public static Window? WindowOf(IVisualTreeElement element)
    {
        for (var current = element; current is not null; current = current.GetVisualParent())
            if (current is Window window)
                return window;

        return null;
    }

    /// <summary>The AutomationId path from the window to the element: the ids of the element and its identified ancestors.</summary>
    public static string PathOf(IVisualTreeElement element)
    {
        var ids = new List<string>();
        for (var current = element; current is not null and not Window; current = current.GetVisualParent())
            if (current is Element { AutomationId: { Length: > 0 } id })
                ids.Add(id);

        ids.Reverse();
        return string.Join(" > ", ids);
    }

    /// <summary>Visible: the element and every visual ancestor have IsVisible.</summary>
    public static bool IsShown(IVisualTreeElement element)
    {
        for (var current = element; current is not null; current = current.GetVisualParent())
            if (current is VisualElement { IsVisible: false })
                return false;

        return true;
    }

    private static string Kebab(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0) text.Append('-');
            text.Append(char.ToLowerInvariant(name[i]));
        }

        return text.ToString();
    }
}
