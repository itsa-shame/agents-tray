using Microsoft.Maui.Controls.Shapes;

namespace AgentsTray.UI.Controls;

/// <summary>
/// The list of a <see cref="SelectBox"/>'s options, drawn over its host: a layer as large as the host with an
/// invisible catcher (a tap beside the list closes it, and nothing under it takes the pointer meanwhile) and
/// the list as wide as the box, under it or, without room there, above it. The chosen option has the
/// selection fill, the others a hover fill. The host puts the layer last, over everything.
/// </summary>
public sealed class SelectPopupLayer : Grid
{
    private const double RowHeight = 32;
    private const double ListPadding = 4;
    private const double ListStroke = 1;
    private const double Gap = 2;
    private static readonly Thickness RowPadding = new(8, 0);

    private readonly Border _list = new()
    {
        StrokeThickness = ListStroke,
        StrokeShape = new RoundRectangle { CornerRadius = 4 },
        Padding = new Thickness(ListPadding),
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start,
    };

    private SelectBox? _owner;

    public SelectPopupLayer()
    {
        IsVisible = false;
        var catcher = new Border { StrokeThickness = 0 };
        catcher.SetDynamicResource(Border.BackgroundProperty, "HitFillBrush");
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Dismiss();
        catcher.GestureRecognizers.Add(tap);
        _list.SetDynamicResource(Border.BackgroundProperty, "SurfaceSolidBrush");
        _list.SetDynamicResource(Border.StrokeProperty, "SurfaceStrokeBrush");
        Add(catcher);
        Add(_list);
    }

    public bool IsOpen => _owner is not null;

    /// <summary>Lists <paramref name="owner"/>'s options at its place inside <paramref name="host"/>, which this layer covers.</summary>
    public void Show(SelectBox owner, VisualElement host)
    {
        Dismiss();
        _owner = owner;
        owner.IsOpen = true;
        _list.Content = Rows(owner);

        var origin = ViewGeometry.PositionIn(owner, host);
        var left = origin.X + SelectBox.RingWidth;
        var boxTop = origin.Y + SelectBox.RingWidth;
        var boxBottom = origin.Y + owner.Height - SelectBox.RingWidth;
        var height = owner.Options.Count * RowHeight + 2 * (ListPadding + ListStroke);
        var below = boxBottom + Gap;
        var above = boxTop - Gap - height;
        var top = below + height <= host.Height || above < 0 ? below : above;

        _list.WidthRequest = Math.Max(0, owner.Width - 2 * SelectBox.RingWidth);
        _list.Margin = new Thickness(left, top, 0, 0);
        IsVisible = true;
    }

    /// <summary>Closes the list; true when one was open (Esc closes it before anything else).</summary>
    public bool Dismiss()
    {
        if (_owner is not { } owner)
        {
            return false;
        }

        _owner = null;
        owner.IsOpen = false;
        IsVisible = false;
        _list.Content = null;
        return true;
    }

    private VerticalStackLayout Rows(SelectBox owner)
    {
        var rows = new VerticalStackLayout();
        foreach (var option in owner.Options)
        {
            rows.Add(Row(owner, option));
        }

        return rows;
    }

    private Grid Row(SelectBox owner, SelectOption option)
    {
        var text = new Label { Text = option.Text };
        text.SetDynamicResource(StyleProperty, "TypeBody");
        var hover = new Border { Content = text, HeightRequest = RowHeight, Padding = RowPadding };
        hover.SetDynamicResource(StyleProperty, "HoverRow");
        hover.Behaviors.Add(new HoverBehavior());
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            Dismiss();
            owner.Choose(option);
        };
        hover.GestureRecognizers.Add(tap);

        // The selection fill sits under the hover fill, so a chosen row under the pointer still looks chosen.
        var row = new Grid { Children = { hover } };
        if (Equals(option.Value, owner.SelectedValue))
        {
            var selection = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 4 }, InputTransparent = true };
            selection.SetDynamicResource(Border.BackgroundProperty, "SelectionFillBrush");
            row.Children.Insert(0, selection);
        }

        return row;
    }
}

/// <summary>Where an element sits inside one of its ancestors, scroll offsets included.</summary>
public static class ViewGeometry
{
    public static Point PositionIn(VisualElement element, VisualElement ancestor)
    {
        double x = 0, y = 0;
        Element? current = element;
        while (current is not null && !ReferenceEquals(current, ancestor))
        {
            if (current is VisualElement visual)
            {
                x += visual.X + visual.TranslationX;
                y += visual.Y + visual.TranslationY;
            }

            current = current.Parent;
            if (current is ScrollView scroll)
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }

        return new Point(x, y);
    }
}
