using AgentsTray.Core.Design;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;
using CoreGraphics;
using Foundation;
using static AgentsTray.App.Mac.ObjC;

namespace AgentsTray.App.Mac;

/// <summary>
/// The menu-bar icon (NSStatusItem) with a template image, so macOS colours it for the menu bar.
/// A click opens the card; a right click (or Control-click) shows the menu under the icon.
/// </summary>
internal sealed class StatusItem : IDisposable
{
    private const double VariableLength = -1;
    private const nint LeftMouseUpMask = 1 << 2;
    private const nint RightMouseUpMask = 1 << 4;
    private const nint RightMouseUpType = 4;
    private const nint ControlKeyMask = 1 << 18;
    private const double ImagePoints = 18;

    private readonly StatusTarget _target = new();
    private readonly IntPtr _item;
    private readonly IntPtr _button;
    private List<Action> _menuActions = [];

    public StatusItem()
    {
        var bar = Send(Class("NSStatusBar"), Sel("systemStatusBar"));
        _item = SendDouble(bar, Sel("statusItemWithLength:"), VariableLength);
        Send(_item, Sel("retain"));
        _button = Send(_item, Sel("button"));
        Send(_button, Sel("setTarget:"), _target.Handle);
        Send(_button, Sel("setAction:"), Sel("statusClicked:"));
        SendNInt(_button, Sel("sendActionOn:"), LeftMouseUpMask | RightMouseUpMask);
        _target.Clicked = OnClicked;
        _target.MenuItemChosen = OnMenuItem;
    }

    public event EventHandler? Activated;

    public event EventHandler? MenuRequested;

    public void Update(IconBitmap icon, string tooltip)
    {
        using var data = NSData.FromArray(PngEncoder.Encode(icon));
        var image = Send(Send(Class("NSImage"), Sel("alloc")), Sel("initWithData:"), data.Handle);
        SendSize(image, Sel("setSize:"), new CGSize(ImagePoints, ImagePoints));
        SendBool(image, Sel("setTemplate:"), true);
        Send(_button, Sel("setImage:"), image);
        Send(image, Sel("release"));
        using var tip = new NSString(tooltip);
        Send(_button, Sel("setToolTip:"), tip.Handle);
    }

    /// <summary>Shows the menu under the icon: attached for one click, then detached so a click opens the card again.</summary>
    public void ShowMenu(IReadOnlyList<MenuEntry> entries)
    {
        _menuActions = [];
        var menu = BuildMenu(entries);
        Send(_item, Sel("setMenu:"), menu);
        Send(_button, Sel("performClick:"), IntPtr.Zero);
        Send(_item, Sel("setMenu:"), IntPtr.Zero);
        Send(menu, Sel("release"));
    }

    /// <summary>The icon's frame on screen (AppKit coordinates: origin at the bottom left of the primary screen); null before it is placed.</summary>
    public ScreenRect? IconFrame()
    {
        var window = Send(_button, Sel("window"));
        return window == IntPtr.Zero ? null : ScreenRectOf(window, "frame");
    }

    /// <summary>The visible frame (without menu bar and Dock) of the screen whose menu bar shows the icon; null when unknown.</summary>
    public ScreenRect? VisibleFrame()
    {
        var window = Send(_button, Sel("window"));
        var screen = window == IntPtr.Zero ? IntPtr.Zero : Send(window, Sel("screen"));
        return screen == IntPtr.Zero ? null : ScreenRectOf(screen, "visibleFrame");
    }

    public void Dispose()
    {
        var bar = Send(Class("NSStatusBar"), Sel("systemStatusBar"));
        Send(bar, Sel("removeStatusItem:"), _item);
        Send(_item, Sel("release"));
        _target.Dispose();
    }

    private void OnClicked()
    {
        var current = Send(SharedApp, Sel("currentEvent"));
        var right = current != IntPtr.Zero
            && (SendReturnNInt(current, Sel("type")) == RightMouseUpType || (SendReturnNInt(current, Sel("modifierFlags")) & ControlKeyMask) != 0);
        (right ? MenuRequested : Activated)?.Invoke(this, EventArgs.Empty);
    }

    private void OnMenuItem(nint tag)
    {
        if (tag > 0 && tag <= _menuActions.Count)
        {
            // After the menu closed, so an action may open the card or a dialog.
            var action = _menuActions[(int)tag - 1];
            NSRunLoop.Main.BeginInvokeOnMainThread(action);
        }
    }

    private IntPtr BuildMenu(IReadOnlyList<MenuEntry> entries)
    {
        using var empty = new NSString("");
        var menu = Send(Send(Class("NSMenu"), Sel("alloc")), Sel("initWithTitle:"), empty.Handle);
        SendBool(menu, Sel("setAutoenablesItems:"), false);
        foreach (var entry in entries)
        {
            switch (entry)
            {
                case MenuSeparator:
                    Send(menu, Sel("addItem:"), Send(Class("NSMenuItem"), Sel("separatorItem")));
                    break;
                case SubMenu sub:
                    var parent = NewItem(sub.Text, IntPtr.Zero);
                    var child = BuildMenu(sub.Items);
                    Send(parent, Sel("setSubmenu:"), child);
                    Send(child, Sel("release"));
                    Send(menu, Sel("addItem:"), parent);
                    Send(parent, Sel("release"));
                    break;
                case MenuCommand command:
                    _menuActions.Add(command.Run);
                    var item = NewItem(command.Text, Sel("menuItemChosen:"));
                    Send(item, Sel("setTarget:"), _target.Handle);
                    SendNInt(item, Sel("setTag:"), _menuActions.Count);
                    SendNInt(item, Sel("setState:"), command.IsChecked ? 1 : 0);
                    SendBool(item, Sel("setEnabled:"), command.IsEnabled);
                    Send(menu, Sel("addItem:"), item);
                    Send(item, Sel("release"));
                    break;
            }
        }

        return menu;
    }

    private static IntPtr NewItem(string title, IntPtr action)
    {
        using var text = new NSString(title);
        using var key = new NSString("");
        return Send(Send(Class("NSMenuItem"), Sel("alloc")), Sel("initWithTitle:action:keyEquivalent:"), text.Handle, action, key.Handle);
    }
}

/// <summary>Receives the status item's and the menu items' actions (an Objective-C target needs an NSObject).</summary>
[Register("AgentsTrayStatusTarget")]
internal sealed class StatusTarget : NSObject
{
    public Action? Clicked { get; set; }

    public Action<nint>? MenuItemChosen { get; set; }

    [Export("statusClicked:")]
    public void StatusClicked(NSObject sender) => Clicked?.Invoke();

    [Export("menuItemChosen:")]
    public void MenuItemClicked(NSObject sender) => MenuItemChosen?.Invoke(SendReturnNInt(sender.Handle, Sel("tag")));
}
