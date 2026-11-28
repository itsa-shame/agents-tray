using AgentsTray.Core.Presentation;
using AgentsTray.UI.Controls;

namespace AgentsTray.UI.Card;

/// <summary>A page that shows session tips over its content (the card, the history window).</summary>
public interface ITipHost
{
    TipLayer Tips { get; }
}

/// <summary>
/// The layer a session row's tip is drawn on: over the whole page, taking no input, and asking for no room (its
/// measure is zero, so a tip never makes the card taller). The tip goes under the row at the pointer, or above the
/// row without room under it, always inside the layer.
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
        IsVisible = false,
    };

    private View? _owner;
    private double _pointerX;

    /// <summary>
    /// The layer itself stays visible (a hidden element is not laid out, so it would have no size to place a tip in);
    /// the tip comes and goes. It is placed from its real laid-out size, not a measure taken as it turns visible (MAUI
    /// measures a view that has just been made visible again wrongly).
    /// </summary>
    public TipLayer()
    {
        InputTransparent = true;
        CascadeInputTransparent = true;
        _view.SizeChanged += (_, _) => Place();
        Add(_view);
    }

    /// <summary>Shows <paramref name="tip"/> for <paramref name="owner"/> (a row somewhere under this layer's parent), the pointer at <paramref name="pointerX"/> on it.</summary>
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
    /// Under the row at the pointer, or above it without room under it, inside the layer; shown once laid out. A new
    /// tip of another size places itself again when its size changes.
    /// </summary>
    private void Place()
    {
        if (_owner is not { } owner || Parent is not VisualElement root || Width <= 0 || Height <= 0 || _view.Width <= 0 || _view.Height <= 0)
        {
            return;
        }

        var origin = ViewGeometry.PositionIn(owner, root);
        var rowLeft = origin.X - X;
        var rowTop = origin.Y - Y;
        var left = Math.Clamp(rowLeft + _pointerX - PointerOffset, Edge, Math.Max(Edge, Width - _view.Width - Edge));
        var below = rowTop + owner.Height + Gap;
        var top = below + _view.Height <= Height - Edge ? below : Math.Max(Edge, rowTop - _view.Height - Gap);
        _view.Margin = new Thickness(left, top, 0, 0);
        _view.Opacity = 1;
    }

    /// <summary>Hides the tip if <paramref name="owner"/>'s is the one shown.</summary>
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

/// <summary>
/// <c>card:HoverTip.Tip</c>: a row shows its session's tip after the pointer rests on it for a moment (on the page's
/// <see cref="TipLayer"/>), and hides it when the pointer leaves or presses.
/// </summary>
public static class HoverTip
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

    public static readonly BindableProperty TipProperty = BindableProperty.CreateAttached(
        "Tip", typeof(SessionTip), typeof(HoverTip), null, propertyChanged: (bindable, _, _) => Attach(bindable));

    private static readonly BindableProperty WatcherProperty = BindableProperty.CreateAttached(
        "Watcher", typeof(Watcher), typeof(HoverTip), null);

    public static SessionTip? GetTip(BindableObject view) => (SessionTip?)view.GetValue(TipProperty);

    public static void SetTip(BindableObject view, SessionTip? value) => view.SetValue(TipProperty, value);

    private static void Attach(BindableObject bindable)
    {
        if (bindable is View view && view.GetValue(WatcherProperty) is null)
        {
            view.SetValue(WatcherProperty, new Watcher(view));
        }
    }

    /// <summary>The page's tip layer: the first <see cref="ITipHost"/> above the row.</summary>
    private static TipLayer? LayerOf(Element element)
    {
        for (var current = element.Parent; current is not null; current = current.Parent)
        {
            if (current is ITipHost host)
            {
                return host.Tips;
            }
        }

        return null;
    }

    private sealed class Watcher
    {
        private readonly View _view;
        private IDispatcherTimer? _timer;
        private double _pointerX;

        public Watcher(View view)
        {
            _view = view;
            var pointer = new PointerGestureRecognizer();
            pointer.PointerEntered += (_, e) => Start(e);
            pointer.PointerMoved += (_, e) => _pointerX = e.GetPosition(_view)?.X ?? _pointerX;
            pointer.PointerExited += (_, _) => Stop();
            pointer.PointerPressed += (_, _) => Stop();
            view.GestureRecognizers.Add(pointer);
        }

        private void Start(PointerEventArgs e)
        {
            _pointerX = e.GetPosition(_view)?.X ?? 0;
            _timer ??= CreateTimer();
            _timer?.Stop();
            _timer?.Start();
        }

        private IDispatcherTimer? CreateTimer()
        {
            if (_view.Dispatcher.CreateTimer() is not { } timer)
            {
                return null;
            }

            timer.Interval = Delay;
            timer.IsRepeating = false;
            timer.Tick += (_, _) =>
            {
                if (GetTip(_view) is { } tip && LayerOf(_view) is { } layer)
                {
                    layer.Show(tip, _view, _pointerX);
                }
            };
            return timer;
        }

        private void Stop()
        {
            _timer?.Stop();
            LayerOf(_view)?.Hide(_view);
        }
    }
}
