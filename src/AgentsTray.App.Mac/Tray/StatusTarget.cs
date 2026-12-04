using Foundation;

using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Tray;

/// <summary>Receives the status item's and the menu items' actions (an Objective-C target needs an NSObject).</summary>
[Register("AgentsTrayStatusTarget")]
internal sealed class StatusTarget : NSObject
{
    public Action? Clicked { get; set; }

    public Action<nint>? MenuItemChosen { get; set; }

    [Export("statusClicked:")]
    public void StatusClicked(NSObject sender)
    {
        Clicked?.Invoke();
    }

    [Export("menuItemChosen:")]
    public void MenuItemClicked(NSObject sender)
    {
        MenuItemChosen?.Invoke(SendReturnNInt(sender.Handle, Sel("tag")));
    }
}