namespace AgentsTray.App.Linux.Tray.StatusNotifier;

/// <summary>Where a click on the tray icon was, in screen coordinates; (0, 0) when the panel does not say.</summary>
internal readonly record struct TrayClick(int X, int Y)
{
    public bool IsKnown => X != 0 || Y != 0;
}