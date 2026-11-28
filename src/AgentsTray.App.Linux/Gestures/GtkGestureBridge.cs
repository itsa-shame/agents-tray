using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using AgentsTray.Core.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Handlers;

namespace AgentsTray.App.Linux.Gestures;

/// <summary>
/// Connects MAUI gesture recognizers to GTK event controllers. The GTK4 backend (maui-labs preview) never
/// does: no handler calls its GtkGestureExtensions.AttachGestures, and that method would only run the
/// recognizers' commands — no Tapped or Pointer* events, no secondary button, no double tap, no pan. The
/// app's own controls (CardButton, SelectBox, ScrollStrip, the session tips…) rely on all of those, so on
/// Linux this bridge raises what MAUI's platform gesture managers raise elsewhere, through the same
/// internal Send* methods (command first, then the event).
/// </summary>
internal static class GtkGestureBridge
{
    private const string MappingKey = "AgentsTray.GtkGestures";
    private const uint PrimaryButton = 1;
    private const uint SecondaryButton = 3;

    private static readonly ConditionalWeakTable<View, Attachment> Attachments = new();

    /// <summary>The event that last ran a tap: the innermost view takes a click, its ancestors do not (as on Windows).</summary>
    private static uint _lastTapEventTime;

    private static bool _missingReported;
    private static bool _registered;

    /// <summary>Hooks every view's handler: GTK handlers chain MAUI's ViewHandler.ViewMapper, so this key runs for each of them.</summary>
    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        ViewHandler.ViewMapper.AppendToMapping(MappingKey, (handler, view) =>
        {
            if (view is View mauiView && handler.PlatformView is Gtk.Widget widget)
            {
                Attachments.GetValue(mauiView, v => new Attachment(v, LogOf(handler))).Bind(widget);
            }
        });
    }

    private static FileLog? LogOf(IViewHandler handler) => handler.MauiContext?.Services.GetService<FileLog>();

    private static ButtonsMask MaskOf(uint button) => button switch
    {
        PrimaryButton => ButtonsMask.Primary,
        SecondaryButton => ButtonsMask.Secondary,
        _ => 0,
    };

    /// <summary>MAUI's getPosition: the point relative to an element, or to the window when it is null.</summary>
    private static Func<IElement?, Point?> PositionFrom(Gtk.Widget widget, double x, double y) => relativeTo =>
    {
        var target = relativeTo is null ? widget.GetRoot() as Gtk.Widget : relativeTo.Handler?.PlatformView as Gtk.Widget;
        if (target is null)
        {
            return null;
        }

        if (ReferenceEquals(target, widget))
        {
            return new Point(x, y);
        }

        var source = new Graphene.Point { X = (float)x, Y = (float)y };
        return widget.ComputePoint(target, source, out var point) ? new Point(point.X, point.Y) : null;
    };

    /// <summary>Runs a Send* call; a MAUI update that renamed it is logged once instead of breaking every click.</summary>
    private static void Raise(Action send, FileLog? log)
    {
        try
        {
            send();
        }
        catch (Exception error) when (error is MissingMethodException or MissingFieldException)
        {
            if (!_missingReported)
            {
                _missingReported = true;
                log?.Error("gestures: MAUI's gesture entry points changed; taps and hover do not reach the card", error);
            }
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendTapped")]
    private static extern void SendTapped(TapGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendPointerEntered")]
    private static extern void SendPointerEntered(PointerGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition, PlatformPointerEventArgs? platformArgs, ButtonsMask button);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendPointerExited")]
    private static extern void SendPointerExited(PointerGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition, PlatformPointerEventArgs? platformArgs, ButtonsMask button);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendPointerMoved")]
    private static extern void SendPointerMoved(PointerGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition, PlatformPointerEventArgs? platformArgs, ButtonsMask button);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendPointerPressed")]
    private static extern void SendPointerPressed(PointerGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition, PlatformPointerEventArgs? platformArgs, ButtonsMask button);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SendPointerReleased")]
    private static extern void SendPointerReleased(PointerGestureRecognizer recognizer, View sender, Func<IElement?, Point?>? getPosition, PlatformPointerEventArgs? platformArgs, ButtonsMask button);

    /// <summary>One view's controllers on its current widget, rebuilt when its recognizers or its widget change.</summary>
    private sealed class Attachment
    {
        private readonly View _view;
        private readonly FileLog? _log;
        private readonly List<Gtk.EventController> _controllers = [];
        private Gtk.Widget? _widget;
        private int _panId;

        public Attachment(View view, FileLog? log)
        {
            _view = view;
            _log = log;
            if (view.GestureRecognizers is INotifyCollectionChanged recognizers)
            {
                recognizers.CollectionChanged += (_, _) => Rebuild();
            }
        }

        public void Bind(Gtk.Widget widget)
        {
            if (!ReferenceEquals(widget, _widget))
            {
                Detach();
                _widget = widget;
            }

            Rebuild();
        }

        private void Detach()
        {
            if (_widget is { } widget)
            {
                foreach (var controller in _controllers)
                {
                    widget.RemoveController(controller);
                }
            }

            _controllers.Clear();
        }

        private void Rebuild()
        {
            Detach();
            if (_widget is not { } widget)
            {
                return;
            }

            var recognizers = _view.GestureRecognizers;
            if (recognizers.Any(r => r is TapGestureRecognizer or PointerGestureRecognizer))
            {
                Add(widget, Clicks(widget));
            }

            if (recognizers.OfType<PointerGestureRecognizer>().Any())
            {
                Add(widget, Motion(widget));
            }

            if (recognizers.OfType<PanGestureRecognizer>().Any())
            {
                Add(widget, Drags());
            }
        }

        private void Add(Gtk.Widget widget, Gtk.EventController controller)
        {
            widget.AddController(controller);
            _controllers.Add(controller);
        }

        /// <summary>Any button: pointer press/release, then taps by button and number of clicks.</summary>
        private Gtk.GestureClick Clicks(Gtk.Widget widget)
        {
            var click = Gtk.GestureClick.New();
            click.SetButton(0);
            click.OnPressed += (_, e) =>
            {
                var button = MaskOf(click.GetCurrentButton());
                Pointers(r => SendPointerPressed(r, _view, PositionFrom(widget, e.X, e.Y), null, button));
            };
            click.OnReleased += (_, e) =>
            {
                var button = MaskOf(click.GetCurrentButton());
                var position = PositionFrom(widget, e.X, e.Y);
                Pointers(r => SendPointerReleased(r, _view, position, null, button));
                Tap(click.GetCurrentEventTime(), button, e.NPress, position);
            };
            return click;
        }

        private void Tap(uint eventTime, ButtonsMask button, int clicks, Func<IElement?, Point?> position)
        {
            if (eventTime != 0 && eventTime == _lastTapEventTime)
            {
                return;
            }

            var taps = _view.GestureRecognizers.OfType<TapGestureRecognizer>()
                .Where(r => (r.Buttons & button) != 0 && r.NumberOfTapsRequired == clicks)
                .ToList();
            if (taps.Count == 0)
            {
                return;
            }

            _lastTapEventTime = eventTime;
            foreach (var tap in taps)
            {
                Raise(() => SendTapped(tap, _view, position), _log);
            }
        }

        private Gtk.EventControllerMotion Motion(Gtk.Widget widget)
        {
            var motion = Gtk.EventControllerMotion.New();
            motion.OnEnter += (_, e) => Pointers(r => SendPointerEntered(r, _view, PositionFrom(widget, e.X, e.Y), null, ButtonsMask.Primary));
            motion.OnMotion += (_, e) => Pointers(r => SendPointerMoved(r, _view, PositionFrom(widget, e.X, e.Y), null, ButtonsMask.Primary));
            motion.OnLeave += (_, _) => Pointers(r => SendPointerExited(r, _view, null, null, ButtonsMask.Primary));
            return motion;
        }

        private Gtk.GestureDrag Drags()
        {
            var drag = Gtk.GestureDrag.New();
            drag.OnDragBegin += (_, _) =>
            {
                _panId++;
                Pans(p => p.SendPanStarted(_view, _panId));
            };
            drag.OnDragUpdate += (_, e) => Pans(p => p.SendPan(_view, e.OffsetX, e.OffsetY, _panId));
            drag.OnDragEnd += (_, _) => Pans(p => p.SendPanCompleted(_view, _panId));
            return drag;
        }

        private void Pointers(Action<PointerGestureRecognizer> send)
        {
            foreach (var recognizer in _view.GestureRecognizers.OfType<PointerGestureRecognizer>().ToList())
            {
                Raise(() => send(recognizer), _log);
            }
        }

        private void Pans(Action<IPanGestureController> send)
        {
            foreach (var recognizer in _view.GestureRecognizers.OfType<PanGestureRecognizer>().ToList())
            {
                send(recognizer);
            }
        }
    }
}
