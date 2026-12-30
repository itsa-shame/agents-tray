using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     An agent's mark (<see cref="AgentMarks" />) in a square of <see cref="Size" />: a mark with a colour of its own in
///     it, the others in the theme's text colour (both brushes from <see cref="ThemeResources" />).
/// </summary>
public sealed partial class AgentMarkView : Grid
{
    public static readonly DependencyProperty AgentProperty = DependencyProperty.Register(
        nameof(Agent), typeof(AgentKind), typeof(AgentMarkView),
        new PropertyMetadata(AgentKind.Claude, (d, _) => ((AgentMarkView)d).Redraw()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(AgentMarkView),
        new PropertyMetadata(40.0, (d, _) => ((AgentMarkView)d).Resize()));

    private readonly Path _path = new() { Stretch = Stretch.Uniform, StrokeThickness = 0 };

    public AgentMarkView()
    {
        IsHitTestVisible = false;
        Children.Add(_path);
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
        Width = Height = _path.Width = _path.Height = Size;
    }

    private void Redraw()
    {
        _path.Data = Icons.Parse(AgentMarks.For(Agent).PathData);
        _path.Fill = ThemeResources.Brush(ThemeResources.MarkFillKey(Agent));
    }
}
