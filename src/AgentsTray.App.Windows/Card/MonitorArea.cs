using static AgentsTray.App.WinUI.Interop.NativeMethods;

namespace AgentsTray.App.WinUI.Card;

/// <summary>The monitor around the tray, its work area and scale, in physical pixels.</summary>
internal sealed record MonitorArea(RECT Monitor, RECT Work, double Scale)
{
    public TaskbarEdge Edge =>
        Work.Top > Monitor.Top ? TaskbarEdge.Top
        : Work.Left > Monitor.Left ? TaskbarEdge.Left
        : Work.Right < Monitor.Right ? TaskbarEdge.Right
        : TaskbarEdge.Bottom;
}
