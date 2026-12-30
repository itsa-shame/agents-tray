using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Sheets;

/// <summary>
///     The grip in a sheet card's corner (SheetFrame): the diagonal resize cursor over it, and a drag that reports how
///     far the pointer has moved since it was pressed. The frame turns the move into the card's size (SheetSizes).
/// </summary>
public sealed partial class SheetResizeGrip : Grid
{
    /// <summary>The pointer went down on the grip: the frame notes the card's size.</summary>
    public event Action? Started;

    /// <summary>The pointer moved while held: how far from where it went down, in window coordinates.</summary>
    public event Action<Point>? Dragged;

    private Point? _pressed;

    public SheetResizeGrip()
    {
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeNorthwestSoutheast);
        PointerPressed += OnPressed;
        PointerMoved += OnMoved;
        PointerReleased += OnReleased;
        PointerCaptureLost += (_, _) => _pressed = null;
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!CapturePointer(e.Pointer)) return;

        _pressed = e.GetCurrentPoint(null).Position;
        Started?.Invoke();
        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed is not { } pressed) return;

        var now = e.GetCurrentPoint(null).Position;
        Dragged?.Invoke(new Point(now.X - pressed.X, now.Y - pressed.Y));
        e.Handled = true;
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed is null) return;

        _pressed = null;
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }
}
