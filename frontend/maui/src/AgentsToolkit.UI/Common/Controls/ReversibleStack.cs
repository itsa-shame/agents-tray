using Microsoft.Maui.Layouts;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     Children one under another like a VerticalStackLayout (no spacing), or bottom-up while <see cref="Reversed" />: the
///     last child on top. Only the arrangement changes: the children, their order in the tree and their sizes stay, so the
///     card turned around for a tray at the top (CardDirection.Downward) rebuilds no views and keeps its height.
/// </summary>
public sealed class ReversibleStack : Layout
{
    public static readonly BindableProperty ReversedProperty = BindableProperty.Create(
        nameof(Reversed), typeof(bool), typeof(ReversibleStack), false,
        propertyChanged: (stack, _, _) => ((ReversibleStack)stack).InvalidateMeasure());

    public bool Reversed
    {
        get => (bool)GetValue(ReversedProperty);
        set => SetValue(ReversedProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager()
    {
        return new Manager(this);
    }

    private sealed class Manager(ReversibleStack stack) : LayoutManager(stack)
    {
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var padding = stack.Padding;
            var inner = widthConstraint - padding.HorizontalThickness;
            var sizes = Visible().Select(child => child.Measure(inner, double.PositiveInfinity)).ToArray();
            var width = (sizes.Length == 0 ? 0 : sizes.Max(size => size.Width)) + padding.HorizontalThickness;
            var height = sizes.Sum(size => size.Height) + padding.VerticalThickness;
            IView view = stack;
            return new Size(
                ResolveConstraints(widthConstraint, view.Width, width, view.MinimumWidth, view.MaximumWidth),
                ResolveConstraints(heightConstraint, view.Height, height, view.MinimumHeight, view.MaximumHeight));
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            var padding = stack.Padding;
            var width = bounds.Width - padding.HorizontalThickness;
            var children = Visible();
            var y = bounds.Y + padding.Top;
            foreach (var child in stack.Reversed ? children.AsEnumerable().Reverse() : children)
            {
                var height = child.DesiredSize.Height;
                child.Arrange(new Rect(bounds.X + padding.Left, y, width, height));
                y += height;
            }

            return bounds.Size;
        }

        private IView[] Visible()
        {
            return [.. stack.Where(child => child.Visibility != Visibility.Collapsed)];
        }
    }
}