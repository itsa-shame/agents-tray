using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A row that highlights on hover like a WinUI list item: <c>Hover.Enabled="True"</c> on a Border gives it the subtle
///     fill under the pointer. Inside it, an element with <c>Hover.Role="Show"</c> appears only then (it keeps its room)
///     and one with <c>Hover.Role="Hide"</c> steps aside (a session's gauge gives way to its buttons).
/// </summary>
public static class Hover
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(Hover), new PropertyMetadata(false, OnEnabledChanged));

    public static readonly DependencyProperty RoleProperty = DependencyProperty.RegisterAttached(
        "Role", typeof(HoverRole), typeof(Hover), new PropertyMetadata(HoverRole.None));

    public static bool GetEnabled(DependencyObject element)
    {
        return (bool)element.GetValue(EnabledProperty);
    }

    public static void SetEnabled(DependencyObject element, bool value)
    {
        element.SetValue(EnabledProperty, value);
    }

    public static HoverRole GetRole(DependencyObject element)
    {
        return (HoverRole)element.GetValue(RoleProperty);
    }

    public static void SetRole(DependencyObject element, HoverRole value)
    {
        element.SetValue(RoleProperty, value);
    }

    /// <summary>
    ///     The hover state of the nearest hover row at or above <paramref name="element" />, as the pointer coming or
    ///     going does (the test engine's hover); false when there is none.
    /// </summary>
    public static bool Set(DependencyObject element, bool hovered)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
            if (current is Border border && GetEnabled(border))
            {
                Apply(border, hovered);
                return true;
            }

        return false;
    }

    private static readonly DependencyProperty RestProperty = DependencyProperty.RegisterAttached(
        "Rest", typeof(Brush), typeof(Hover), new PropertyMetadata(null));

    private static void OnEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not Border border || e.NewValue is not true) return;

        border.Background ??= ThemeResources.Brush("ClearBrush");
        border.SetValue(RestProperty, border.Background);
        border.PointerEntered += (_, _) => Apply(border, true);
        border.PointerExited += (_, _) => Apply(border, false);
        border.PointerCanceled += (_, _) => Apply(border, false);
        border.Loaded += (_, _) => Apply(border, false);
    }

    private static void Apply(Border border, bool hovered)
    {
        var rest = (Brush?)border.GetValue(RestProperty) ?? ThemeResources.Brush("ClearBrush");
        border.Background = hovered ? ThemeResources.Brush("SubtleFillHoverBrush") : rest;
        foreach (var child in Descendants(border))
            switch (GetRole(child))
            {
                case HoverRole.Show when child is UIElement shown:
                    shown.Opacity = hovered ? 1 : 0;
                    shown.IsHitTestVisible = hovered;
                    break;
                case HoverRole.Hide when child is UIElement hidden:
                    hidden.Visibility = hovered ? Visibility.Collapsed : Visibility.Visible;
                    break;
                case HoverRole.Reveal when child is UIElement revealed:
                    revealed.Visibility = hovered ? Visibility.Visible : Visibility.Collapsed;
                    break;
            }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var deeper in Descendants(child)) yield return deeper;
        }
    }
}

public enum HoverRole
{
    None,

    /// <summary>Seen and clickable only under the pointer; its room is kept.</summary>
    Show,

    /// <summary>Collapsed under the pointer.</summary>
    Hide,

    /// <summary>Collapsed until the pointer comes (takes the place of a Hide sibling).</summary>
    Reveal
}
