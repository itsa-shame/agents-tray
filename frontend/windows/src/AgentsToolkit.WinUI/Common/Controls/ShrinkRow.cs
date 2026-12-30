using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     Children side by side like a horizontal StackPanel, except that the row never grows past the width it is given:
///     children marked <c>ShrinkRow.Shrinks="True"</c> give up the excess, the last one first (<see cref="RowFit" />), and
///     are measured again at the width left, so a text among them ends in "…" instead of running under its neighbours.
///     Unbounded (an Auto column), the row is as wide as its children.
/// </summary>
public sealed partial class ShrinkRow : Panel
{
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(ShrinkRow),
        new PropertyMetadata(0.0, (d, _) => ((ShrinkRow)d).InvalidateMeasure()));

    public static readonly DependencyProperty ShrinksProperty = DependencyProperty.RegisterAttached(
        "Shrinks", typeof(bool), typeof(ShrinkRow), new PropertyMetadata(false));

    private double[] _widths = [];

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public static bool GetShrinks(DependencyObject element)
    {
        return (bool)element.GetValue(ShrinksProperty);
    }

    public static void SetShrinks(DependencyObject element, bool value)
    {
        element.SetValue(ShrinksProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var children = Visible();
        var natural = new double[children.Count];
        var shrinks = new bool[children.Count];
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Measure(new Size(double.PositiveInfinity, availableSize.Height));
            natural[i] = children[i].DesiredSize.Width;
            shrinks[i] = GetShrinks(children[i]);
        }

        _widths = RowFit.Widths(natural, shrinks, Spacing, availableSize.Width).ToArray();
        var tallest = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            if (_widths[i] < natural[i]) children[i].Measure(new Size(_widths[i], availableSize.Height));
            tallest = Math.Max(tallest, children[i].DesiredSize.Height);
        }

        return new Size(_widths.Sum() + Spacing * Math.Max(0, children.Count - 1), tallest);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = Visible();
        if (_widths.Length != children.Count)
        {
            // A child turned visible or collapsed since the last measure (a button's text set after it showed): it is
            // placed at its own width now and the row measures again, instead of leaving it out until something else
            // changes.
            _widths = children.Select(child => child.DesiredSize.Width).ToArray();
            InvalidateMeasure();
        }

        var x = 0.0;
        for (var i = 0; i < children.Count && i < _widths.Length; i++)
        {
            children[i].Arrange(new Rect(x, 0, _widths[i], finalSize.Height));
            x += _widths[i] + Spacing;
        }

        return finalSize;
    }

    private List<UIElement> Visible()
    {
        return Children.Where(child => child.Visibility == Visibility.Visible).ToList();
    }
}
