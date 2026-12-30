using AgentsToolkit.WinUI.Common.Platform;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Menus;

/// <summary>
///     The card's menus (add, view, a tile's, folders, configurations) as WinUI menu flyouts over the window that asks,
///     built from the shared menu model. An entry with an id carries <c>menu-item:&lt;id&gt;</c> as its AutomationId
///     (docs/testing/harness/ui-ids.md). The chosen command runs once the flyout has closed.
/// </summary>
public static class CardMenus
{
    /// <summary>Opens <paramref name="menu" /> at the pointer over <paramref name="target" />, or under it without one.</summary>
    public static void Show(IReadOnlyList<MenuEntry> menu, FrameworkElement target, Point? at = null)
    {
        var flyout = new MenuFlyout { Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft };
        foreach (var item in Items(menu, target.DispatcherQueue)) flyout.Items.Add(item);

        if (at is { } point)
            flyout.ShowAt(target, new FlyoutShowOptions { Position = point });
        else
            flyout.ShowAt(target);
    }

    /// <summary>
    ///     A submenu of another menu (the folder menu's rows) opened beside its row; a command chosen there also runs
    ///     <paramref name="chosen" /> (the other menu closes).
    /// </summary>
    public static void ShowBeside(IReadOnlyList<MenuEntry> menu, FrameworkElement target, Action chosen)
    {
        var flyout = new MenuFlyout { Placement = FlyoutPlacementMode.RightEdgeAlignedTop };
        foreach (var item in Items(menu, target.DispatcherQueue, chosen)) flyout.Items.Add(item);
        flyout.ShowAt(target);
    }

    private static IEnumerable<MenuFlyoutItemBase> Items(IReadOnlyList<MenuEntry> menu, DispatcherQueue queue,
        Action? chosen = null)
    {
        foreach (var entry in menu)
            yield return entry switch
            {
                MenuCommand command => Command(command, queue, chosen),
                SubMenu sub => Sub(sub, queue, chosen),
                _ => new MenuFlyoutSeparator()
            };
    }

    private static MenuFlyoutItemBase Command(MenuCommand command, DispatcherQueue queue, Action? chosen)
    {
        MenuFlyoutItem item = command.IsChecked
            ? new ToggleMenuFlyoutItem { IsChecked = true }
            : new MenuFlyoutItem();
        item.Text = command.Text;
        item.IsEnabled = command.IsEnabled;
        if (command.IsDefault) item.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        if (command.Id is { } id) AutomationProperties.SetAutomationId(item, "menu-item:" + id);
        item.Click += (_, _) =>
        {
            chosen?.Invoke();
            queue.TryEnqueue(() => command.Run());
        };
        return item;
    }

    private static MenuFlyoutSubItem Sub(SubMenu sub, DispatcherQueue queue, Action? chosen)
    {
        var item = new MenuFlyoutSubItem { Text = sub.Text };
        foreach (var child in Items(sub.Items, queue, chosen)) item.Items.Add(child);
        return item;
    }
}
