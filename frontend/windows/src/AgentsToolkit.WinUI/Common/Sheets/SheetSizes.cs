using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Sheets;

/// <summary>
///     The size a sheet's card takes when its corner grip is dragged. The card sits in the middle of the window, so the
///     corner follows the pointer when each side grows by the pointer's move. It is never smaller than it opens and
///     never bigger than the room the window gives it.
/// </summary>
public static class SheetSizes
{
    /// <param name="start">The card's size when the drag began.</param>
    /// <param name="moved">How far the pointer moved since then.</param>
    /// <param name="minimum">The size the card opens with.</param>
    /// <param name="room">The window's room for the card (its size less the card's margins).</param>
    public static Size Resized(Size start, Point moved, Size minimum, Size room) =>
        new(Clamp(start.Width + 2 * moved.X, minimum.Width, room.Width),
            Clamp(start.Height + 2 * moved.Y, minimum.Height, room.Height));

    /// <summary>A side's length: at least its opening length, at most the room (unless the room is the smaller).</summary>
    private static double Clamp(double length, double minimum, double room) =>
        Math.Clamp(length, minimum, Math.Max(minimum, room));
}
