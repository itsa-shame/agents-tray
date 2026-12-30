using AgentsToolkit.WinUI.Common.Platform;


using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Tray;

/// <summary>
///     The tray menu as a classic Win32 popup menu at the pointer (what Windows' own tray icons use);
///     Windows 11 draws it rounded, and the uxtheme app mode makes it follow light/dark.
/// </summary>
internal static class PopupMenu
{
    private const int ForceDark = 2;
    private const int ForceLight = 3;

    public static void Show(IReadOnlyList<MenuEntry> entries, IntPtr owner, bool light)
    {
        SetMenuTheme(light);
        var actions = new List<Action>();
        var menu = Build(entries, actions);
        try
        {
            GetCursorPos(out var point);
            // The owner must be foreground, or the menu does not close when the user clicks elsewhere.
            SetForegroundWindow(owner);
            var chosen = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_NONOTIFY, point.X, point.Y, owner,
                IntPtr.Zero);
            PostMessageW(owner, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            if (chosen > 0 && chosen <= actions.Count) actions[chosen - 1]();
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private static IntPtr Build(IReadOnlyList<MenuEntry> entries, List<Action> actions)
    {
        var menu = CreatePopupMenu();
        foreach (var entry in entries)
            switch (entry)
            {
                case MenuSeparator:
                    AppendMenuW(menu, MF_SEPARATOR, IntPtr.Zero, null);
                    break;
                case SubMenu sub:
                    AppendMenuW(menu, MF_POPUP, Build(sub.Items, actions), Escape(sub.Text));
                    break;
                case MenuCommand command:
                    actions.Add(command.Run);
                    var id = (uint)actions.Count;
                    AppendMenuW(menu,
                        MF_STRING | (command.IsChecked ? MF_CHECKED : 0) | (command.IsEnabled ? 0 : MF_GRAYED),
                        (IntPtr)id, Escape(command.Text));
                    if (command.IsDefault) SetMenuDefaultItem(menu, id, 0);

                    break;
            }

        return menu;
    }

    /// <summary>Ampersands in folder names must not become access keys.</summary>
    private static string Escape(string text)
    {
        return text.Replace("&", "&&", StringComparison.Ordinal);
    }

    private static void SetMenuTheme(bool light)
    {
        try
        {
            SetPreferredAppMode(light ? ForceLight : ForceDark);
            FlushMenuThemes();
        }
        catch (EntryPointNotFoundException)
        {
            // An older Windows: menus stay light.
        }
    }
}