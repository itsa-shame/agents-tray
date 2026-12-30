using AgentsToolkit.UI.Common.Controls;
using AgentsToolkit.UI.Components.Tips.Models;

namespace AgentsToolkit.UI.Components.Tips;

/// <summary>
///     The layer a session row's tip is drawn on: over the whole page, taking no input, and asking for no room (its
///     measure is zero, so a tip never makes the card taller). The tip goes under the row at the pointer, or above the
///     row without room under it, always inside the layer.
/// </summary>
public sealed class TipLayer : Grid
{
    private const double Gap = 4;
    private const double Edge = 8;
    private const double PointerOffset = 24;

    private readonly SessionTipView _view = new()
    {
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start,
        IsVisible = false
    };

    private View? _owner;
    private double _pointerX;

    /// <summary>
    ///     The layer itself stays visible (a hidden element is not laid out, so it would have no size to place a tip in);
    ///     the tip comes and goes. It is placed from its real laid-out size, not a measure taken as it turns visible (MAUI
    ///     measures a view that has just been made visible again wrongly).
    /// </summary>
    public TipLayer()
    {
        InputTransparent = true;
        CascadeInputTransparent = true;
        _view.SizeChanged += (_, _) => Place();
        Add(_view);
    }

    /// <summary>
    ///     Shows <paramref name="tip" /> for <paramref name="owner" /> (a row somewhere under this layer's parent), the
    ///     pointer at <paramref name="pointerX" /> on it.
    /// </summary>
    public void Show(SessionTip tip, View owner, double pointerX)
    {
        _owner = owner;
        _pointerX = pointerX;
        _view.BindingContext = tip;
        _view.Opacity = 0;
        _view.IsVisible = true;
        Place();
        Dispatcher.Dispatch(Place);
    }

    /// <summary>
    ///     Under the row at the pointer, or above it without room under it, inside the layer; shown once laid out. A new
    ///     tip of another size places itself again when its size changes.
    /// </summary>
    private void Place()
    {
        if (_owner is not { } owner || Parent is not VisualElement root || Width <= 0 || Height <= 0 ||
            _view.Width <= 0 || _view.Height <= 0) return;

        var origin = ViewGeometry.PositionIn(owner, root);
        var rowLeft = origin.X - X;
        var rowTop = origin.Y - Y;
        var left = Math.Clamp(rowLeft + _pointerX - PointerOffset, Edge, Math.Max(Edge, Width - _view.Width - Edge));
        var below = rowTop + owner.Height + Gap;
        var top = below + _view.Height <= Height - Edge ? below : Math.Max(Edge, rowTop - _view.Height - Gap);
        _view.Margin = new Thickness(left, top, 0, 0);
        _view.Opacity = 1;
    }

    /// <summary>Hides the tip if <paramref name="owner" />'s is the one shown.</summary>
    public void Hide(View owner)
    {
        if (ReferenceEquals(owner, _owner))
        {
            _owner = null;
            _view.IsVisible = false;
        }
    }

    /// <summary>The tip is measured and laid out, but the layer asks its parent for no room.</summary>
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        base.MeasureOverride(widthConstraint, heightConstraint);
        return Size.Zero;
    }
}