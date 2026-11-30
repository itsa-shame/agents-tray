using Microsoft.Maui.Controls.Shapes;

namespace AgentsTray.UI.Controls;

/// <summary>
///     The list of a <see cref="SelectBox" />'s options, drawn over its host: a layer as large as the host with an
///     invisible catcher (a tap beside the list closes it, and nothing under it takes the pointer meanwhile) and
///     the list as wide as the box (or its <see cref="SelectBox.PopupWidth" />, kept inside the host), under it or, with
///     more
///     room there, above it; a list longer than the room scrolls. The chosen option has the selection fill, the others a
///     hover
///     fill, and every row shows its whole text as a tip. The host puts the layer last, over everything.
/// </summary>
public sealed class SelectPopupLayer : Grid
{
    private const double RowHeight = 32;
    private const double ListPadding = 4;
    private const double ListStroke = 1;
    private const double Gap = 2;
    private const double Edge = 8;
    private static readonly Thickness RowPadding = new(8, 0);

    private readonly Border _list = new()
    {
        StrokeThickness = ListStroke,
        StrokeShape = new RoundRectangle { CornerRadius = 4 },
        Padding = new Thickness(ListPadding),
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start
    };

    // One scroll view and one stack of rows for the layer's life: a new list swaps the rows only.
    private readonly VerticalStackLayout _rows = new();
    private readonly ScrollView _scroll = new() { Orientation = ScrollOrientation.Vertical };

    private SelectBox? _owner;

    public SelectPopupLayer()
    {
        IsVisible = false;
        var catcher = new Border { StrokeThickness = 0 };
        catcher.SetDynamicResource(BackgroundProperty, "HitFillBrush");
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Later(_owner, () => Dismiss());
        catcher.GestureRecognizers.Add(tap);
        _list.SetDynamicResource(BackgroundProperty, "SurfaceSolidBrush");
        _list.SetDynamicResource(Border.StrokeProperty, "SurfaceStrokeBrush");
        _scroll.Content = _rows;
        _list.Content = _scroll;
        Add(catcher);
        Add(_list);
    }

    public bool IsOpen => _owner is not null;

    /// <summary>
    ///     Lists <paramref name="owner" />'s options at its place inside <paramref name="host" />, which this layer
    ///     covers.
    /// </summary>
    public void Show(SelectBox owner, VisualElement host)
    {
        Dismiss();
        _owner = owner;
        owner.IsOpen = true;

        var origin = ViewGeometry.PositionIn(owner, host);
        var boxTop = origin.Y + SelectBox.RingWidth;
        var boxBottom = origin.Y + owner.Height - SelectBox.RingWidth;
        var frame = 2 * (ListPadding + ListStroke);
        var content = owner.Options.Count * RowHeight;
        var below = boxBottom + Gap;
        var roomBelow = host.Height - Edge - below - frame;
        var roomAbove = boxTop - Gap - Edge - frame;
        var down = content <= roomBelow || roomBelow >= roomAbove;
        var shown = Math.Max(RowHeight, Math.Min(content, down ? roomBelow : roomAbove));
        var top = down ? below : boxTop - Gap - frame - shown;

        var width = Math.Min(Math.Max(owner.Width - 2 * SelectBox.RingWidth, owner.PopupWidth), host.Width - 2 * Edge);
        var left = Math.Max(Edge, Math.Min(origin.X + SelectBox.RingWidth, host.Width - Edge - width));
        _rows.Clear();
        foreach (var option in owner.Options) _rows.Add(Row(owner, option));

        _scroll.HeightRequest = shown;
        _list.WidthRequest = Math.Max(0, width);
        _list.Margin = new Thickness(left, top, 0, 0);
        IsVisible = true;
        _ = _scroll.ScrollToAsync(0, 0, false);
    }

    /// <summary>Closes the list; true when one was open (Esc closes it before anything else).</summary>
    public bool Dismiss()
    {
        if (_owner is not { } owner) return false;

        _owner = null;
        owner.IsOpen = false;
        IsVisible = false;
        _rows.Clear();
        return true;
    }

    /// <summary>
    ///     Runs <paramref name="action" /> on the next turn of the UI loop, while <paramref name="owner" />'s list is still
    ///     the one
    ///     open: a tap's handler must not remove the row it came from (Mac Catalyst's gestures stuck then, and the next list
    ///     took no click).
    /// </summary>
    private void Later(SelectBox? owner, Action action)
    {
        Dispatcher.Dispatch(() =>
        {
            if (owner is not null && ReferenceEquals(_owner, owner)) action();
        });
    }

    private Grid Row(SelectBox owner, SelectOption option)
    {
        var text = new Label { Text = option.Text };
        text.SetDynamicResource(StyleProperty, "TypeBody");
        text.LineBreakMode = LineBreakMode.TailTruncation;
        text.VerticalOptions = LayoutOptions.Center;
        var hover = new Border { Content = text, HeightRequest = RowHeight, Padding = RowPadding };
        ToolTipProperties.SetText(hover, option.Text);
        hover.SetDynamicResource(StyleProperty, "HoverRow");
        hover.Behaviors.Add(new HoverBehavior());
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Later(owner, () =>
        {
            Dismiss();
            owner.Choose(option);
        });
        hover.GestureRecognizers.Add(tap);

        // The selection fill sits under the hover fill, so a chosen row under the pointer still looks chosen.
        var row = new Grid { Children = { hover } };
        if (Equals(option.Value, owner.SelectedValue))
        {
            var selection = new Border
                { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 4 }, InputTransparent = true };
            selection.SetDynamicResource(BackgroundProperty, "SelectionFillBrush");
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