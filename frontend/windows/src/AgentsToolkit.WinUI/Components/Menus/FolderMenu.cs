using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Components.Menus.Models;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using VirtualKey = Windows.System.VirtualKey;

namespace AgentsToolkit.WinUI.Components.Menus;

/// <summary>
///     The card's "New agent in" menu as a flyout of its own: a search box (focused, Enter starts the first folder it
///     leaves), the folders it matches, each with a hide button but the default one, then the rest of the menu as rows
///     whose submenus open beside them (CardMenus). Ids as the menu flyouts': <c>menu-item:choose-folder</c>; the search
///     <c>folder-search</c>, a folder's row <c>folder:&lt;n&gt;</c> and its hide button <c>folder-hide:&lt;n&gt;</c> by
///     its place in the whole list (docs/testing/harness/ui-ids.md).
/// </summary>
public static class FolderMenu
{
    private const double Width = 340;
    private const double ListMaxHeight = 320;
    private const double PresenterPadding = 4;

    /// <summary>Opens the menu at the pointer over <paramref name="target" />, or under it without one.</summary>
    public static void Show(FolderMenuModel model, FrameworkElement target, Point? at = null)
    {
        var queue = target.DispatcherQueue;
        // Not held to the card's window, as the menu flyouts are not: the card is narrower than the menu.
        var flyout = new Flyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft, ShouldConstrainToRootBounds = false,
            FlyoutPresenterStyle = PresenterStyle()
        };
        var hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var search = new TextBox { PlaceholderText = model.SearchPlaceholder, Margin = new Thickness(4, 4, 4, 6) };
        AutomationProperties.SetAutomationId(search, "folder-search");
        var list = new StackPanel();
        var none = new TextBlock
        {
            Text = model.NoMatch, Visibility = Visibility.Collapsed, Margin = new Thickness(12, 6, 12, 6),
            Style = Resource<Style>("TypeCaption")
        };

        IReadOnlyList<FolderMenuRow> Matching()
        {
            var text = search.Text.Trim();
            return model.Folders.Where(row => !hidden.Contains(row.Folder) &&
                                              (text.Length == 0 ||
                                               row.Folder.Contains(text, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        void Fill()
        {
            list.Children.Clear();
            var rows = Matching();
            foreach (var row in rows)
                list.Children.Add(FolderRow(row, IndexOf(model, row), flyout, queue, () =>
                {
                    hidden.Add(row.Folder);
                    queue.TryEnqueue(() => row.Hide!());
                    Fill();
                }, model.HideTip));
            none.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        search.TextChanged += (_, _) => Fill();
        search.KeyDown += (_, e) => OnSearchKey(e, Matching(), list, flyout, queue);
        Fill();

        var panel = new StackPanel { Width = Width };
        panel.Children.Add(search);
        panel.Children.Add(new ScrollViewer { Content = list, MaxHeight = ListMaxHeight });
        panel.Children.Add(none);
        foreach (var entry in model.Rest) panel.Children.Add(RestRow(entry, flyout, queue));

        flyout.Content = panel;
        flyout.Opened += (_, _) => search.Focus(FocusState.Programmatic);
        if (at is { } point)
            flyout.ShowAt(target, new FlyoutShowOptions { Position = point });
        else
            flyout.ShowAt(target);
    }

    /// <summary>Enter starts the first folder the search leaves; Down moves into the list.</summary>
    private static void OnSearchKey(KeyRoutedEventArgs e, IReadOnlyList<FolderMenuRow> rows, StackPanel list,
        Flyout flyout, DispatcherQueue queue)
    {
        if (e.Key == VirtualKey.Enter && rows.Count > 0)
        {
            e.Handled = true;
            Choose(flyout, queue, rows[0].Start);
        }
        else if (e.Key == VirtualKey.Down && list.Children.Count > 0 && list.Children[0] is Grid row &&
                 row.Children.Count > 0 && row.Children[0] is Button first)
        {
            e.Handled = true;
            first.Focus(FocusState.Keyboard);
        }
    }

    private static Grid FolderRow(FolderMenuRow row, int index, Flyout flyout, DispatcherQueue queue, Action hide,
        string hideTip)
    {
        var text = new TextBlock { Text = row.Folder, Style = Resource<Style>("TypeBody") };
        if (row.IsDefault) text.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        Ellipsis.SetMiddle(text, true);
        var start = MenuButton(text, () => Choose(flyout, queue, row.Start));
        AutomationProperties.SetAutomationId(start, $"folder:{index}");
        ToolTipService.SetToolTip(start, row.Folder);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(start);
        if (row.Hide is null) return grid;

        var button = new CardButton { Kind = ButtonKind.Icon, Icon = Icons.EyeOff, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetAutomationId(button, $"folder-hide:{index}");
        ToolTipService.SetToolTip(button, hideTip);
        button.Click += (_, _) => hide();
        Grid.SetColumn(button, 1);
        grid.Children.Add(button);
        return grid;
    }

    /// <summary>The menu's other entries: a command, a submenu that opens beside its row, a line.</summary>
    private static UIElement RestRow(MenuEntry entry, Flyout flyout, DispatcherQueue queue)
    {
        switch (entry)
        {
            case MenuCommand command:
            {
                var button = MenuButton(new TextBlock { Text = command.Text, Style = Resource<Style>("TypeBody") },
                    () => Choose(flyout, queue, command.Run));
                button.IsEnabled = command.IsEnabled;
                if (command.Id is { } id) AutomationProperties.SetAutomationId(button, "menu-item:" + id);
                return button;
            }
            case SubMenu sub:
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(new TextBlock { Text = sub.Text, Style = Resource<Style>("TypeBody") });
                var chevron = new Glyph { Icon = Icons.ChevronRight, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(chevron, 1);
                row.Children.Add(chevron);
                Button? button = null;
                button = MenuButton(row, () => CardMenus.ShowBeside(sub.Items, button!, () => flyout.Hide()));
                return button;
            }
            default:
                return new Rectangle { Style = Resource<Style>("TableLine"), Margin = new Thickness(0, 4, 0, 4) };
        }
    }

    /// <summary>A menu's frame: a thin padding, no sideways scrolling (a long folder is cut in its middle instead).</summary>
    private static Style PresenterStyle()
    {
        var style = new Style(typeof(FlyoutPresenter));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(PresenterPadding)));
        style.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, Width + 4 * PresenterPadding));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollModeProperty, ScrollMode.Disabled));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled));
        return style;
    }

    private static Button MenuButton(UIElement content, Action click)
    {
        var button = new Button { Content = content, Style = Resource<Style>("MenuRow") };
        button.Click += (_, _) => click();
        return button;
    }

    /// <summary>The flyout closes first; the choice runs once it has (as the menu flyouts' commands do).</summary>
    private static void Choose(Flyout flyout, DispatcherQueue queue, Action run)
    {
        flyout.Hide();
        queue.TryEnqueue(() => run());
    }

    private static int IndexOf(FolderMenuModel model, FolderMenuRow row)
    {
        for (var i = 0; i < model.Folders.Count; i++)
            if (ReferenceEquals(model.Folders[i], row)) return i;

        return -1;
    }

    private static T Resource<T>(string key)
    {
        return (T)Application.Current.Resources[key];
    }
}
