using AgentsToolkit.Domain.Config;
using AgentsToolkit.UI.Design;
using Microsoft.Maui.Controls.Shapes;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     A tile colour on an element, as the theme's resource (<see cref="ThemeResources.TileTintKey" />), so a theme change
///     repaints it: <c>controls:TileTint.Color</c> sets a background (a swatch), <c>controls:TileTint.Fill</c> a shape's
///     fill (the disc behind a list line's mark). Keep it off elements with hover or selection triggers: a value set from
///     code would outrank them.
/// </summary>
public static class TileTint
{
    public static readonly BindableProperty ColorProperty = BindableProperty.CreateAttached(
        "Color", typeof(TileColor), typeof(TileTint), TileColor.None, propertyChanged: OnColorChanged);

    public static readonly BindableProperty FillProperty = BindableProperty.CreateAttached(
        "Fill", typeof(TileColor), typeof(TileTint), TileColor.None, propertyChanged: OnFillChanged);

    public static TileColor GetColor(BindableObject view)
    {
        return (TileColor)view.GetValue(ColorProperty);
    }

    public static void SetColor(BindableObject view, TileColor value)
    {
        view.SetValue(ColorProperty, value);
    }

    public static TileColor GetFill(BindableObject view)
    {
        return (TileColor)view.GetValue(FillProperty);
    }

    public static void SetFill(BindableObject view, TileColor value)
    {
        view.SetValue(FillProperty, value);
    }

    private static void OnColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is VisualElement element)
            element.SetDynamicResource(VisualElement.BackgroundProperty,
                ThemeResources.TileTintKey((TileColor)newValue));
    }

    private static void OnFillChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is Shape shape)
            shape.SetDynamicResource(Shape.FillProperty, ThemeResources.TileTintKey((TileColor)newValue));
    }
}