using AgentsTray.Core.Platform;
using CoreGraphics;
using UIKit;
using static AgentsTray.App.Mac.ObjC;

namespace AgentsTray.App.Mac;

/// <summary>
/// The card's NSWindow (Catalyst's UINSWindow), made to behave like a menu-bar extra's panel: no title and no window
/// buttons; not closable, minimizable or movable (Cmd+W or a title-bar double click would otherwise close the card's
/// scene for good or send it to the Dock); floating above other windows, on whichever Space is active and over
/// full-screen apps, left in place by Exposé and the desktop reveal; shown and hidden by ordering it in and out. Catalyst exposes no NSWindow and creates it only
/// after the scene connects, so it is looked up among the app's windows by the UIWindow it hosts each time; every
/// message is checked with respondsToSelector first.
/// </summary>
internal static class CardPanel
{
    private const nint FloatingLevel = 3; // NSFloatingWindowLevel
    private const nint TitleHidden = 1; // NSWindowTitleHidden
    private const nint CloseButton = 0; // NSWindowCloseButton, then miniaturize, then zoom
    private const nint ZoomButton = 2;
    private const nuint ClosableMask = 1 << 1; // NSWindowStyleMaskClosable
    private const nuint MiniaturizableMask = 1 << 2; // NSWindowStyleMaskMiniaturizable

    // NSWindowCollectionBehavior, one of each exclusive group: MoveToActiveSpace | Stationary | IgnoresCycle | FullScreenAuxiliary.
    // Stationary, not Transient: macOS "hides" a Transient window during Exposé by moving it past the screen's edge, and
    // "click wallpaper to reveal desktop" (on by default since macOS 14) is such an Exposé. The click that hid the card
    // left it there, server-side only (AppKit still reported the old frame), so the next show opened it above the menu bar.
    private const nuint PanelBehavior = (1 << 1) | (1 << 4) | (1 << 6) | (1 << 8);

    /// <summary>
    /// The NSWindow hosting <paramref name="window"/> (UINSWindow lists its UIWindows as "uiWindows"); without that
    /// property, the app's only UINSWindow. IntPtr.Zero until Catalyst has created it.
    /// </summary>
    public static IntPtr Find(UIWindow window)
    {
        var listsHosted = false;
        var host = IntPtr.Zero;
        var hosts = 0;
        foreach (var candidate in Items(Send(SharedApp, Sel("windows"))))
        {
            if (RespondsTo(candidate, "uiWindows"))
            {
                listsHosted = true;
                var hosted = Send(candidate, Sel("uiWindows"));
                if (hosted != IntPtr.Zero && SendReturnBool(hosted, Sel("containsObject:"), window.Handle))
                {
                    return candidate;
                }
            }
            else if (ClassName(candidate) == "UINSWindow")
            {
                host = candidate;
                hosts++;
            }
        }

        return !listsHosted && hosts == 1 ? host : IntPtr.Zero;
    }

    /// <summary>Applies the panel's chrome; idempotent, so it runs again before every show (Catalyst may reset parts of it).</summary>
    public static void Style(IntPtr panel)
    {
        if (RespondsTo(panel, "styleMask") && RespondsTo(panel, "setStyleMask:"))
        {
            var mask = SendReturnNUInt(panel, Sel("styleMask"));
            var wanted = mask & ~(ClosableMask | MiniaturizableMask);
            if (wanted != mask)
            {
                SendNUInt(panel, Sel("setStyleMask:"), wanted);
            }
        }

        if (RespondsTo(panel, "setTitleVisibility:"))
        {
            SendNInt(panel, Sel("setTitleVisibility:"), TitleHidden);
        }

        if (RespondsTo(panel, "setTitlebarAppearsTransparent:"))
        {
            SendBool(panel, Sel("setTitlebarAppearsTransparent:"), true);
        }

        if (RespondsTo(panel, "setLevel:"))
        {
            SendNInt(panel, Sel("setLevel:"), FloatingLevel);
        }

        if (RespondsTo(panel, "setMovable:"))
        {
            SendBool(panel, Sel("setMovable:"), false);
        }

        if (RespondsTo(panel, "setCollectionBehavior:"))
        {
            SendNUInt(panel, Sel("setCollectionBehavior:"), PanelBehavior);
        }

        // Last: a new style mask rebuilds the title bar, buttons included.
        HideButtons(panel);
    }

    /// <summary>Brings the panel forward and makes it key; in front of its level even when the app could not be activated.</summary>
    public static void Show(IntPtr panel)
    {
        Send(panel, Sel("makeKeyAndOrderFront:"), IntPtr.Zero);
        if (RespondsTo(panel, "orderFrontRegardless"))
        {
            Send(panel, Sel("orderFrontRegardless"));
        }
    }

    public static void Hide(IntPtr panel) => Send(panel, Sel("orderOut:"), IntPtr.Zero);

    public static bool IsVisible(IntPtr panel) => IsTrue(panel, "isVisible");

    public static bool IsKey(IntPtr panel) => IsTrue(panel, "isKeyWindow");

    public static ScreenRect Frame(IntPtr panel) => ScreenRectOf(panel, "frame");

    /// <summary>Moves the panel without resizing it; the top-left corner in AppKit coordinates.</summary>
    public static void MoveTopLeft(IntPtr panel, double x, double top) =>
        SendPoint(panel, Sel("setFrameTopLeftPoint:"), new CGPoint(x, top));

    private static void HideButtons(IntPtr panel)
    {
        if (!RespondsTo(panel, "standardWindowButton:"))
        {
            return;
        }

        for (var kind = CloseButton; kind <= ZoomButton; kind++)
        {
            var button = SendNInt(panel, Sel("standardWindowButton:"), kind);
            if (button != IntPtr.Zero)
            {
                SendBool(button, Sel("setHidden:"), true);
            }
        }
    }
}
