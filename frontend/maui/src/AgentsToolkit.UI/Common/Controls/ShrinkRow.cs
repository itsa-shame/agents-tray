using AgentsToolkit.UI.Design;
using Microsoft.Maui.Layouts;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     Children side by side like a HorizontalStackLayout, except that the row never grows past the width it is
///     given: children marked <c>ShrinkRow.Shrinks="True"</c> give up the excess, the last one first (RowFit), and
///     are measured again at the width left, so a label among them ends in "…" (TailTruncation) instead of running
///     under its neighbours. A HorizontalStackLayout measures every child with unlimited width, so its labels never
///     truncate. Unbounded (an Auto column), the row is as wide as its children.
/// </summary>
public sealed class ShrinkRow : Layout
{
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(
        nameof(Spacing), typeof(double), typeof(ShrinkRow), 0d,
        propertyChanged: (row, _, _) => ((ShrinkRow)row).InvalidateMeasure());

    public static readonly BindableProperty ShrinksProperty = BindableProperty.CreateAttached(
        "Shrinks", typeof(bool), typeof(ShrinkRow), false,
        propertyChanged: (child, _, _) => ((child as Element)?.Parent as ShrinkRow)?.InvalidateMeasure());

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public static bool GetShrinks(BindableObject view)
    {
        return (bool)view.GetValue(ShrinksProperty);
    }

    public static void SetShrinks(BindableObject view, bool value)
    {
        view.SetValue(ShrinksProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager()
    {
        return new Manager(this);
    }

    private sealed class Manager(ShrinkRow row) : LayoutManager(row)
    {
        private IView[] _children = [];
        private double[] _measuredAt = [];
        private double[] _natural = [];
        private bool[] _shrinks = [];

        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var padding = row.Padding;
            var height = heightConstraint - padding.VerticalThickness;
            _children = [.. row.Where(child => child.Visibility != Visibility.Collapsed)];
            _natural = [.. _children.Select(child => child.Measure(double.PositiveInfinity, height).Width)];
            _measuredAt = [.. _children.Select(_ => double.PositiveInfinity)];
            _shrinks = [.. _children.Select(child => child is BindableObject bindable && GetShrinks(bindable))];
            var widths = Fit(widthConstraint - padding.HorizontalThickness, height);

            var tallest = _children.Length == 0 ? 0 : _children.Max(child => child.DesiredSize.Height);
            var width = widths.Sum() + row.Spacing * Math.Max(0, _children.Length - 1) + padding.HorizontalThickness;
            IView view = row;
            return new Size(
                ResolveConstraints(widthConstraint, view.Width, width, view.MinimumWidth, view.MaximumWidth),
                ResolveConstraints(heightConstraint, view.Height, tallest + padding.VerticalThickness,
                    view.MinimumHeight, view.MaximumHeight));
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            var padding = row.Padding;
            var height = bounds.Height - padding.VerticalThickness;
            // The parent may arrange the row narrower than it was measured (a Center or Start row in a tight cell).
            var widths = Fit(bounds.Width - padding.HorizontalThickness, height);
            var x = bounds.X + padding.Left;
            for (var i = 0; i < _children.Length; i++)
            {
                _children[i].Arrange(new Rect(x, bounds.Y + padding.Top, widths[i], height));
                x += widths[i] + row.Spacing;
            }

            return bounds.Size;
        }

        /// <summary>
        ///     The children's widths within <paramref name="available" />. A child is measured again whenever its width
        ///     changes: at the narrower width when it has to shrink, unbounded again when it has room after all.
        /// </summary>
        private double[] Fit(double available, double height)
        {
            var widths = RowFit.Widths(_natural, _shrinks, row.Spacing, available).ToArray();
            for (var i = 0; i < widths.Length; i++)
            {
                var measureAt = widths[i] < _natural[i] ? widths[i] : double.PositiveInfinity;
                if (measureAt != _measuredAt[i])
                {
                    _children[i].Measure(measureAt, height);
                    _measuredAt[i] = measureAt;
                }
            }

            return widths;
        }
    }
}