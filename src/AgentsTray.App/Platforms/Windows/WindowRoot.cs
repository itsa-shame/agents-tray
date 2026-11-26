using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using NativeWindow = Microsoft.UI.Xaml.Window;
using WinBorder = Microsoft.UI.Xaml.Controls.Border;
using WinBrush = Microsoft.UI.Xaml.Media.Brush;
using WinControl = Microsoft.UI.Xaml.Controls.Control;
using WinPanel = Microsoft.UI.Xaml.Controls.Panel;
using WinSolidColorBrush = Microsoft.UI.Xaml.Media.SolidColorBrush;

namespace AgentsTray.App.WinUI;

/// <summary>
/// MAUI paints opaque backgrounds on the WinUI elements around a page; acrylic shows only where the
/// window is transparent, so they are cleared down to the page (whose card draws its own veil).
/// </summary>
internal static class WindowRoot
{
    private const int MaxDepth = 16;

    /// <summary>Elements already watched, so showing the card again does not add callbacks.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, object> Watched = new();

    /// <summary>MAUI's own panel for page content: below it the card draws itself.</summary>
    private const string PageContentType = "ContentPanel";

    public static void MakeTransparent(NativeWindow native, bool transparent)
    {
        if (native.Content is not FrameworkElement root)
        {
            return;
        }

        WinBrush? brush = transparent ? new WinSolidColorBrush(Microsoft.UI.Colors.Transparent) : null;
        Clear(root, brush, 0);
    }

    /// <summary>
    /// MAUI puts its own title bar (AppTitleBarContainer, 32 px with the window title) above the page
    /// and keeps the page's NavigationView content (ContentGrid) 32 px below it; the card has no title
    /// bar, so both are undone. MAUI sets them again later (activation, resizing), which left an empty
    /// strip above the card and pushed its bottom out of the window; so each element is also watched
    /// and put back the moment MAUI changes it.
    /// </summary>
    public static void HideMauiTitleBar(NativeWindow native)
    {
        if (native.Content is not DependencyObject root)
        {
            return;
        }

        if (Find(root, "AppTitleBarContainer", 0) is { } titleBar)
        {
            Collapse(titleBar);
            Watch(titleBar, UIElement.VisibilityProperty, Collapse);
        }

        if (Find(root, "ContentGrid", 0) is { } content)
        {
            ZeroMargin(content);
            Watch(content, FrameworkElement.MarginProperty, ZeroMargin);
        }
    }

    private static void Collapse(FrameworkElement element)
    {
        if (element.Visibility != Microsoft.UI.Xaml.Visibility.Collapsed)
        {
            element.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
        }
    }

    private static void ZeroMargin(FrameworkElement element)
    {
        if (element.Margin != default)
        {
            element.Margin = default;
        }
    }

    /// <summary>Runs <paramref name="restore"/> whenever <paramref name="property"/> changes; once per element.</summary>
    private static void Watch(FrameworkElement element, DependencyProperty property, Action<FrameworkElement> restore)
    {
        if (Watched.TryGetValue(element, out _))
        {
            return;
        }

        element.RegisterPropertyChangedCallback(property, (sender, _) => restore((FrameworkElement)sender));
        Watched.Add(element, new object());
    }

    private static FrameworkElement? Find(DependencyObject element, string name, int depth)
    {
        if (element is FrameworkElement { Name: var elementName } framework && elementName == name)
        {
            return framework;
        }

        if (depth > MaxDepth)
        {
            return null;
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            if (Find(VisualTreeHelper.GetChild(element, i), name, depth + 1) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static void Clear(DependencyObject element, WinBrush? brush, int depth)
    {
        if (depth > MaxDepth || element.GetType().Name == PageContentType)
        {
            return;
        }

        switch (element)
        {
            case WinPanel panel:
                panel.Background = brush;
                break;
            case WinControl control:
                control.Background = brush;
                break;
            case WinBorder border:
                border.Background = brush;
                break;
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            Clear(VisualTreeHelper.GetChild(element, i), brush, depth + 1);
        }
    }
}
