using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     What the engine reports about a control and journals before and after an action: its type and id, visible /
///     enabled, its place in the window, its text, the texts shown inside it, its tooltip, the state properties the
///     controls have (checked, toggled, selected value, placeholder, search match…), a select's options, and for an
///     identified control the plain values of the item it shows (<see cref="ModelProps" />). The same keys the MAUI
///     engine reports, so the specs read both. UI thread only.
/// </summary>
public static class ElementProps
{
    /// <summary>State properties read when a control has them, by name, and the key each is reported under.</summary>
    private static readonly (string Property, string Key)[] StateProperties =
    [
        ("IsChecked", "isChecked"), ("IsOn", "isToggled"), ("IsToggled", "isToggled"), ("IsSelected", "isSelected"),
        ("IsDropDownOpen", "isOpen"), ("IsOpen", "isOpen"), ("IsMatch", "isMatch"), ("SelectedValue", "selectedValue"),
        ("SelectedIndex", "selectedIndex"), ("PlaceholderText", "placeholder"), ("Placeholder", "placeholder"),
        ("Detail", "detail"), ("Value", "value"), ("Kind", "kind"), ("Icon", "icon"), ("IsCheckBox", "isCheckBox")
    ];

    private const int MaxTexts = 12;

    public static IReadOnlyDictionary<string, object?> Of(DependencyObject element)
    {
        try
        {
            return Collect(element);
        }
        catch (COMException)
        {
            // The action took the control out of its window (a page that changed): it is gone, as the MAUI engine saw it.
            return new Dictionary<string, object?>
                { ["type"] = element.GetType().Name, ["visible"] = false, ["enabled"] = false, ["detached"] = true };
        }
    }

    private static IReadOnlyDictionary<string, object?> Collect(DependencyObject element)
    {
        var id = VisualTree.IdOf(element);
        var window = VisualTree.WindowOf(element);
        var props = new Dictionary<string, object?>
        {
            ["type"] = element.GetType().Name,
            ["id"] = id.Length > 0 ? id : null,
            ["path"] = VisualTree.PathOf(element),
            ["window"] = window is null ? null : VisualTree.WindowName(window),
            ["visible"] = VisualTree.IsShown(element),
            ["enabled"] = element is not Control control || control.IsEnabled,
            ["bounds"] = Bounds(element),
            ["text"] = TextOf(element),
            ["context"] = (element as FrameworkElement)?.DataContext?.GetType().Name
        };
        foreach (var (property, key) in StateProperties)
            if (!props.ContainsKey(key) && Read(element, property) is { } value)
                props[key] = Plain(value);

        if (element is Control { FocusState: not FocusState.Unfocused }) props["isFocused"] = true;
        // A password box tells whether it holds anything, never what (Add machine empties it after the probe).
        if (element is PasswordBox password) props["isEmpty"] = password.Password.Length == 0;
        if (Read(element, "Options") is IEnumerable options && element is not ItemsControl) props["options"] = Options(options);
        if (ToolTipService.GetToolTip(element) is string { Length: > 0 } tip) props["tooltip"] = tip;

        var texts = ShownTexts(element);
        if (texts.Count > 0) props["texts"] = texts;
        if (props["id"] is not null && (element as FrameworkElement)?.DataContext is { } context &&
            ModelProps.Of(context) is { Count: > 0 } model)
            props["model"] = model;

        return props;
    }

    /// <summary>The texts shown inside the element, in visual order, at most <see cref="MaxTexts" />.</summary>
    public static IReadOnlyList<string> ShownTexts(DependencyObject element)
    {
        return VisualTree.Descendants(element)
            .OfType<TextBlock>()
            .Where(text => !string.IsNullOrEmpty(text.Text) && VisualTree.IsShown(text))
            .Select(text => AgentsToolkit.WinUI.Common.Controls.Ellipsis.GetFullText(text) ?? text.Text)
            .Take(MaxTexts)
            .ToList();
    }

    /// <summary>The element's frame in its window's content coordinates; null before layout.</summary>
    public static IReadOnlyDictionary<string, double>? Bounds(DependencyObject element)
    {
        if (element is not FrameworkElement visual || visual.ActualWidth <= 0 && visual.ActualHeight <= 0) return null;

        var origin = new Point(0, 0);
        try
        {
            if (VisualTree.WindowOf(element)?.Content is UIElement content)
                origin = visual.TransformToVisual(content).TransformPoint(origin);
        }
        catch (ArgumentException)
        {
            // Not in that tree (a closed popup): its own origin.
        }

        return new Dictionary<string, double>
        {
            ["x"] = Math.Round(origin.X, 1), ["y"] = Math.Round(origin.Y, 1), ["width"] = visual.ActualWidth,
            ["height"] = visual.ActualHeight
        };
    }

    public static string? TextOf(DependencyObject element)
    {
        return element switch
        {
            // A path fitted with a middle ellipsis reports its whole text, as the MAUI label kept it.
            TextBlock text => AgentsToolkit.WinUI.Common.Controls.Ellipsis.GetFullText(text) ?? text.Text,
            TextBox box => box.Text,
            MenuFlyoutItem item => item.Text,
            ContentControl { Content: string content } => content,
            _ => Read(element, "Text") as string
        };
    }

    /// <summary>A select's options in their order: each value as <c>select</c> takes it, and its text.</summary>
    private static List<Dictionary<string, string>> Options(IEnumerable options)
    {
        return options.Cast<object>()
            .Select(option => new Dictionary<string, string>
            {
                ["value"] = Convert.ToString(Read(option, "Value"), CultureInfo.InvariantCulture) ?? "",
                ["text"] = Read(option, "Text") as string ?? option.ToString() ?? ""
            })
            .ToList();
    }

    public static object? Read(object element, string name)
    {
        var property = element.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        return property is { CanRead: true } && property.GetIndexParameters().Length == 0
            ? property.GetValue(element)
            : null;
    }

    /// <summary>A value JSON can carry: primitives and strings as they are, enums by name, the rest as text.</summary>
    private static object? Plain(object value)
    {
        return value switch
        {
            string or bool or int or long or double or float or decimal => value,
            Enum => value.ToString(),
            _ => value.ToString()
        };
    }
}
