using AgentsTray.Core.Presentation;
using AgentsTray.UI.Platform;
using Microsoft.Maui.Controls.Shapes;

namespace AgentsTray.UI.Controls;

/// <summary>A page that shows the app's own menus over its content (the card, the history window).</summary>
public interface IMenuHost
{
    MenuLayer Menus { get; }
}

/// <summary>
/// The app's own menus (the card's "+", the folder arrow, the view button, a tile's and a history tab's menus), drawn
/// over the page the same way on every system: native menus fitted none of them (an action sheet on macOS ran across
/// the screen as one row of buttons, GTK's grew past the screen and ignored Esc), and their style differed. A layer as
/// large as its parent: while a menu is open, an invisible catcher under it closes it on a click beside it (nothing
/// under it takes the pointer meanwhile), and the menu sits at the pointer, inside the layer (<see cref="MenuPlacement"/>);
/// a long one scrolls. A submenu replaces the list with its entries under a row that goes back. The layer follows the
/// pointer over its parent to know where to open. Closed, it is hidden, so it takes no input and asks for no room; it
/// is never made input-transparent instead (Mac Catalyst kept a layer switched back from InputTransparent untouchable:
/// the menu showed and every click went through it). Hidden, it has no size of its own, so the menu is placed in its
/// parent's. The host puts it last, over everything, covering its parent.
/// </summary>
public sealed class MenuLayer : Grid
{
    private const double ListPadding = 4;
    private const double Stroke = 1;
    private const double Edge = 8;
    private const double Corner = 8;

    private readonly Border _catcher = new() { StrokeThickness = 0 };

    private readonly Border _panel = new()
    {
        StrokeThickness = Stroke,
        StrokeShape = new RoundRectangle { CornerRadius = Corner },
        Padding = new Thickness(ListPadding),
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start,
    };

    // One list and one scroll view for the layer's life: a level change swaps the rows only.
    private readonly VerticalStackLayout _list = new();
    private readonly ScrollView _scroll = new() { Orientation = ScrollOrientation.Vertical };

    private readonly Stack<(string? Title, IReadOnlyList<MenuEntry> Entries)> _levels = new();
    private readonly PointerGestureRecognizer _pointerWatch = new();
    private TaskCompletionSource<MenuCommand?>? _pending;
    private View? _watched;
    private Point? _pointer;
    private Point _anchor;
    private Size _area;

    public MenuLayer()
    {
        IsVisible = false;
        _catcher.SetDynamicResource(Border.BackgroundProperty, "HitFillBrush");
        var close = new TapGestureRecognizer { Buttons = ButtonsMask.Primary | ButtonsMask.Secondary };
        close.Tapped += (_, _) => Later(() => Close(null));
        _catcher.GestureRecognizers.Add(close);
        _panel.SetDynamicResource(Border.BackgroundProperty, "SurfaceSolidBrush");
        _panel.SetDynamicResource(Border.StrokeProperty, "SurfaceStrokeBrush");
        _scroll.Content = _list;
        _panel.Content = _scroll;
        _pointerWatch.PointerEntered += (_, e) => Remember(e);
        _pointerWatch.PointerMoved += (_, e) => Remember(e);
        Add(_catcher);
        Add(_panel);
    }

    public bool IsOpen => _pending is not null;

    /// <summary>
    /// Opens <paramref name="menu"/> at the pointer (the layer's top left when the pointer was never seen) and completes
    /// with the chosen command, or null when the menu was closed without one. The menu is closed by then, so the caller
    /// runs the command (a dialog or a picker it opens does not sit under the menu).
    /// </summary>
    public Task<MenuCommand?> ShowAsync(IReadOnlyList<MenuEntry> menu)
    {
        Close(null);
        if (_watched is not { Width: > 0, Height: > 0 } parent)
        {
            return Task.FromResult<MenuCommand?>(null);
        }

        _pending = new TaskCompletionSource<MenuCommand?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _area = new Size(parent.Width, parent.Height);
        _anchor = _pointer ?? new Point(Edge, Edge);
        _levels.Clear();
        _levels.Push((null, menu));
        IsVisible = true;
        Render();
        return _pending.Task;
    }

    /// <summary>Esc: back out of a submenu, else close. False when no menu was open (the Esc is someone else's).</summary>
    public bool Back()
    {
        if (!IsOpen)
        {
            return false;
        }

        if (_levels.Count > 1)
        {
            _levels.Pop();
            Render();
        }
        else
        {
            Close(null);
        }

        return true;
    }

    /// <summary>Closes an open menu without a choice (the card hides, the window closes).</summary>
    public void Dismiss() => Close(null);

    /// <summary>Lays out the menu's content, but asks the parent for no room: an open menu never makes the card taller.</summary>
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        base.MeasureOverride(widthConstraint, heightConstraint);
        return Size.Zero;
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();
        _watched?.GestureRecognizers.Remove(_pointerWatch);
        _watched = Parent as View;
        _watched?.GestureRecognizers.Add(_pointerWatch);
    }

    private void Remember(PointerEventArgs e)
    {
        if (!IsOpen && e.GetPosition(_watched) is { } position)
        {
            _pointer = position;
        }
    }

    /// <summary>
    /// Shows the current level: its rows, then size and place from what they ask for. A row's tap changes the level or
    /// closes the menu only after its handler has returned (<see cref="Later"/>): removing the row whose recognizer is
    /// still running left Mac Catalyst's gestures stuck, and no row took a click any more.
    /// </summary>
    private void Render()
    {
        var (title, entries) = _levels.Peek();
        var built = MenuRows.Build(title, entries, command => Later(() => Close(command)), sub => Later(() => Open(sub)), () => Later(() => Back()));
        _list.Clear();
        foreach (var row in built.Rows)
        {
            _list.Add(row);
        }

        // The rows' height is known exactly; given to the list, the scroll view's content can never keep a stale size
        // (on GTK a list refilled in place kept the previous one: the last row was cut off, blank and dead).
        _list.HeightRequest = built.Height;

        var chrome = 2 * (ListPadding + Stroke);
        var frame = MenuPlacement.Place(_area.Width, _area.Height, _anchor.X, _anchor.Y, MenuRows.Width(built), built.Height, chrome, Edge);
        _scroll.HeightRequest = frame.ListHeight;
        _panel.WidthRequest = frame.Width;
        _panel.HeightRequest = frame.Height;
        _panel.Margin = new Thickness(frame.Left, frame.Top, 0, 0);
        _ = _scroll.ScrollToAsync(0, 0, animated: false);
    }

    /// <summary>Runs <paramref name="action"/> on the next turn of the UI loop, while the menu is still open.</summary>
    private void Later(Action action) => Dispatcher.Dispatch(() =>
    {
        if (IsOpen)
        {
            action();
        }
    });

    private void Open(SubMenu sub)
    {
        _levels.Push((sub.Text, sub.Items));
        Render();
    }

    private void Close(MenuCommand? chosen)
    {
        if (_pending is not { } pending)
        {
            return;
        }

        _pending = null;
        _levels.Clear();
        IsVisible = false;
        _list.Clear();
        pending.TrySetResult(chosen);
    }
}
