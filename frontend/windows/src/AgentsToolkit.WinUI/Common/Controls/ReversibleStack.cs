using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     Children stacked top to bottom, or bottom to top while <see cref="Reversed" />: a card opened downward from a tray
///     at the top mirrors its sections, each with its divider on the far side, without moving anything inside them.
/// </summary>
public sealed partial class ReversibleStack : Panel
{
    public static readonly DependencyProperty ReversedProperty = DependencyProperty.Register(
        nameof(Reversed), typeof(bool), typeof(ReversibleStack),
        new PropertyMetadata(false, (d, _) => ((ReversibleStack)d).InvalidateArrange()));

    public bool Reversed
    {
        get => (bool)GetValue(ReversedProperty);
        set => SetValue(ReversedProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (var child in Children)
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = 0.0;
        var order = Reversed ? Children.Reverse() : Children;
        foreach (var child in order)
        {
            child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
            y += child.DesiredSize.Height;
        }

        return finalSize;
    }
}
