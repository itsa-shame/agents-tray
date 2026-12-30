namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>A rectangle in AppKit screen coordinates: points, origin at the bottom left of the primary screen, y up.</summary>
public readonly record struct ScreenRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Top => Y + Height;

    public double MidX => X + Width / 2;

    public bool IsEmpty => !(Width > 0 && Height > 0);
}