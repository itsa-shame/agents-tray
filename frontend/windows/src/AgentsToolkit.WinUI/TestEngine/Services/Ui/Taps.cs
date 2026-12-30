using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     Clicks a control the way a person does, without moving the desktop's pointer: a button (a card button, a menu
///     item, a check box) through its UI Automation peer (Invoke, Toggle or Select), which raises its Click and runs its
///     command; any other element through its <see cref="Tap" /> command. A composite control (a row) is clicked through
///     the first part inside it that takes the click and has no id of its own. UI thread only.
/// </summary>
public static class Taps
{
    public static void Tap(DependencyObject element, bool secondary, int taps)
    {
        // A double click (rename a subscription, record a shortcut): the element's or its part's DoubleTap action.
        if (taps == 2 && !secondary)
        {
            var owner = DoubleTap.GetAction(element) is not null
                ? element
                : VisualTree.Descendants(element)
                    .FirstOrDefault(part => VisualTree.IdOf(part).Length == 0 && DoubleTap.GetAction(part) is not null);
            if (owner is not null && DoubleTap.Invoke(owner)) return;
        }

        for (var i = 0; i < taps; i++)
        {
            var target = Takes(element, secondary)
                ? element
                : VisualTree.Descendants(element)
                      .FirstOrDefault(part => VisualTree.IdOf(part).Length == 0 && Takes(part, secondary))
                  ?? throw new EngineException(RpcErrorCodes.NotActionable,
                      $"{VisualTree.PathOf(element)} ({element.GetType().Name}) takes no " +
                      $"{(secondary ? "secondary click" : "click")}.");
            Click(target, secondary);
        }
    }

    /// <summary>Whether the control itself takes a click of this kind.</summary>
    public static bool Takes(DependencyObject element, bool secondary)
    {
        if (secondary) return Microsoft.UI.Xaml.Controls.Primitives.FlyoutBase.GetAttachedFlyout(element as FrameworkElement) is not null
                              || AgentsToolkit.WinUI.Common.Controls.Tap.GetRightCommand(element) is not null;

        return Peer(element) is { } peer && (peer.GetPattern(PatternInterface.Invoke) is not null ||
                                             peer.GetPattern(PatternInterface.Toggle) is not null ||
                                             peer.GetPattern(PatternInterface.SelectionItem) is not null)
               || AgentsToolkit.WinUI.Common.Controls.Tap.GetCommand(element) is not null;
    }

    private static void Click(DependencyObject element, bool secondary)
    {
        if (secondary)
        {
            if (!AgentsToolkit.WinUI.Common.Controls.Tap.Invoke(element, true) && element is FrameworkElement owner)
                FlyoutBase.ShowAttachedFlyout(owner);
            return;
        }

        if (AgentsToolkit.WinUI.Common.Controls.Tap.GetCommand(element) is not null)
        {
            AgentsToolkit.WinUI.Common.Controls.Tap.Invoke(element);
            return;
        }

        var peer = Peer(element) ?? throw new EngineException(RpcErrorCodes.NotActionable,
            $"{VisualTree.PathOf(element)} has no automation peer to click.");
        switch (peer.GetPattern(PatternInterface.Invoke), peer.GetPattern(PatternInterface.Toggle),
                    peer.GetPattern(PatternInterface.SelectionItem))
        {
            case (IInvokeProvider invoke, _, _):
                invoke.Invoke();
                break;
            case (_, IToggleProvider toggle, _):
                toggle.Toggle();
                break;
            case (_, _, ISelectionItemProvider select):
                select.Select();
                break;
            default:
                throw new EngineException(RpcErrorCodes.NotActionable,
                    $"{VisualTree.PathOf(element)} ({element.GetType().Name}) cannot be clicked.");
        }
    }

    private static AutomationPeer? Peer(DependencyObject element)
    {
        return element is UIElement ui
            ? FrameworkElementAutomationPeer.FromElement(ui) ?? FrameworkElementAutomationPeer.CreatePeerForElement(ui)
            : null;
    }
}
