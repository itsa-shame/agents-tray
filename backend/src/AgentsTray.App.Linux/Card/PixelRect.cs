namespace AgentsTray.App.Linux.Card;

/// <summary>A rectangle in X11 screen pixels: origin at the top left, y down.</summary>
internal readonly record struct PixelRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool Contains(double x, double y)
    {
        return x >= X && x < Right && y >= Y && y < Bottom;
    }
}