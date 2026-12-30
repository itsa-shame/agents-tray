using System.Globalization;
using System.Reflection;
using AgentsToolkit.UI.Common.Controls;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     What the engine reports about a control and journals before and after an action: its type and id, visible /
///     enabled, its place in the window, its text, the texts shown inside it, its tooltip, the state properties the
///     app's controls have (checked, toggled, selected value, placeholder, search match…), a select's options, and for
///     an identified control the plain values of the item it shows (<see cref="ModelProps" />: a session row's title,
///     working, context). UI thread only.
/// </summary>
public static class ElementProps
{
    /// <summary>State properties read when a control has them, by name, so the app's own controls need no adapter.</summary>
    private static readonly string[] StateProperties =
    [
        "IsChecked", "IsToggled", "IsSelected", "IsOpen", "IsMatch", "IsFocused", "SelectedValue", "SelectedIndex",
        "Placeholder", "Detail", "Value", "Kind", "Icon", "IsCheckBox"
    ];

    private const int MaxTexts = 12;

    public static IReadOnlyDictionary<string, object?> Of(IVisualTreeElement element)
    {
        var props = new Dictionary<string, object?>
        {
            ["type"] = element.GetType().Name,
            ["id"] = (element as Element)?.AutomationId is { Length: > 0 } id ? id : null,
            ["path"] = VisualTree.PathOf(element),
            ["window"] = VisualTree.WindowOf(element) is { } window ? VisualTree.WindowName(window) : null,
            ["visible"] = VisualTree.IsShown(element),
            ["enabled"] = element is not VisualElement visual || visual.IsEnabled,
            ["bounds"] = Bounds(element),
            ["text"] = Read(element, "Text") as string,
            ["context"] = (element as BindableObject)?.BindingContext?.GetType().Name
        };
        foreach (var name in StateProperties)
            if (Read(element, name) is { } value)
                props[Camel(name)] = Plain(value);

        if (element is SelectBox box) props["options"] = Options(box);
        if (element is BindableObject bindable && ToolTipProperties.GetText(bindable) is string { Length: > 0 } tip)
            props["tooltip"] = tip;

        var texts = ShownTexts(element);
        if (texts.Count > 0) props["texts"] = texts;
        if (props["id"] is not null && (element as BindableObject)?.BindingContext is { } context &&
            ModelProps.Of(context) is { Count: > 0 } model)
            props["model"] = model;

        return props;
    }

    /// <summary>The texts of the labels shown inside the element, in visual order, at most <see cref="MaxTexts" />.</summary>
    public static IReadOnlyList<string> ShownTexts(IVisualTreeElement element)
    {
        return VisualTree.Descendants(element)
            .OfType<Label>()
            .Where(label => !string.IsNullOrEmpty(label.Text) && VisualTree.IsShown(label))
            .Select(label => label.Text)
            .Take(MaxTexts)
            .ToList();
    }

    /// <summary>The element's frame in its window's coordinates, scroll offsets taken off; null before layout.</summary>
    public static IReadOnlyDictionary<string, double>? Bounds(IVisualTreeElement element)
    {
        if (element is not VisualElement visual || visual.Width < 0 || visual.Height < 0) return null;

        double x = 0, y = 0;
        for (var current = element; current is VisualElement step; current = current.GetVisualParent())
        {
            x += step.Frame.X;
            y += step.Frame.Y;
            if (step is ScrollView scroll && !ReferenceEquals(step, element))
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }

        return new Dictionary<string, double>
            { ["x"] = Math.Round(x, 1), ["y"] = Math.Round(y, 1), ["width"] = visual.Width, ["height"] = visual.Height };
    }

    /// <summary>A select's options in their order: each value as <c>select</c> takes it (its option row's id after <c>select-option:</c>), and its text.</summary>
    private static List<Dictionary<string, string>> Options(SelectBox box)
    {
        return box.Options
            .Select(option => new Dictionary<string, string>
            {
                ["value"] = Convert.ToString(option.Value, CultureInfo.InvariantCulture) ?? "", ["text"] = option.Text
            })
            .ToList();
    }

    private static object? Read(IVisualTreeElement element, string name)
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

    private static string Camel(string name)
    {
        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}
