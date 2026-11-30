using AgentsTray.Core.Agents;
using AgentsTray.Core.Design;
using AgentsTray.UI.Design;
using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace AgentsTray.UI.Controls;

/// <summary>
///     An agent's mark (<see cref="AgentMarks" />) in a square of <see cref="Size" />: Claude in its own
///     colour, the others in the theme's text colour (both resources from <see cref="ThemeResources" />).
/// </summary>
public sealed class AgentMarkView : ContentView
{
    public static readonly BindableProperty AgentProperty = BindableProperty.Create(
        nameof(Agent), typeof(AgentKind), typeof(AgentMarkView), AgentKind.Claude,
        propertyChanged: (b, _, _) => ((AgentMarkView)b).Redraw());

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(AgentMarkView), 40.0,
        propertyChanged: (b, _, _) => ((AgentMarkView)b).Resize());

    private readonly ShapePath _path = new()
    {
        Aspect = Icons.FillAspect,
        StrokeThickness = 0,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    public AgentMarkView()
    {
        InputTransparent = true;
        Content = _path;
        Resize();
        Redraw();
    }

    public AgentKind Agent
    {
        get => (AgentKind)GetValue(AgentProperty);
        set => SetValue(AgentProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    private void Resize()
    {
        WidthRequest = HeightRequest = Size;
        _path.WidthRequest = _path.HeightRequest = Size;
        Redraw();
    }

    private void Redraw()
    {
        // Always a resource: a value set from code would outrank every later dynamic resource.
        _path.Data = Icons.Fitted(AgentMarks.For(Agent).PathData, Size);
        _path.SetDynamicResource(Shape.FillProperty, ThemeResources.MarkFillKey(Agent));
    }
}