using AgentsToolkit.UI.Components.Tips.Models;

namespace AgentsToolkit.UI.Components.Tips;

/// <summary>
///     <c>card:HoverTip.Tip</c>: a row shows its session's tip after the pointer rests on it for a moment (on the page's
///     <see cref="TipLayer" />), and hides it when the pointer leaves or presses.
/// </summary>
public static class HoverTip
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

    public static readonly BindableProperty TipProperty = BindableProperty.CreateAttached(
        "Tip", typeof(SessionTip), typeof(HoverTip), null, propertyChanged: (bindable, _, _) => Attach(bindable));

    private static readonly BindableProperty WatcherProperty = BindableProperty.CreateAttached(
        "Watcher", typeof(Watcher), typeof(HoverTip), null);

    public static SessionTip? GetTip(BindableObject view)
    {
        return (SessionTip?)view.GetValue(TipProperty);
    }

    public static void SetTip(BindableObject view, SessionTip? value)
    {
        view.SetValue(TipProperty, value);
    }

    private static void Attach(BindableObject bindable)
    {
        if (bindable is View view && view.GetValue(WatcherProperty) is null)
            view.SetValue(WatcherProperty, new Watcher(view));
    }

    /// <summary>The page's tip layer: the first <see cref="ITipHost" /> above the row.</summary>
    private static TipLayer? LayerOf(Element element)
    {
        for (var current = element.Parent; current is not null; current = current.Parent)
            if (current is ITipHost host)
                return host.Tips;

        return null;
    }

    private sealed class Watcher
    {
        private readonly View _view;
        private double _pointerX;
        private IDispatcherTimer? _timer;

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
            if (_view.Dispatcher.CreateTimer() is not { } timer) return null;

            timer.Interval = Delay;
            timer.IsRepeating = false;
            timer.Tick += (_, _) =>
            {
                if (GetTip(_view) is { } tip && LayerOf(_view) is { } layer) layer.Show(tip, _view, _pointerX);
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