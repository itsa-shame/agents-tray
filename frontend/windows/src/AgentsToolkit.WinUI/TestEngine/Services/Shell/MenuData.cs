using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.Common.Platform;

namespace AgentsToolkit.WinUI.TestEngine.Services.Shell;

/// <summary>A menu (<see cref="MenuEntry" /> list) as JSON data, and choosing an entry by its texts.</summary>
public static class MenuData
{
    public static IReadOnlyList<Dictionary<string, object?>> Of(IReadOnlyList<MenuEntry> menu)
    {
        return menu.Select(Entry).ToList();
    }

    /// <summary>
    ///     The command at <paramref name="path" />: the texts of the submenus down to it and its own text
    ///     (<c>["Language", "Русский"]</c>).
    /// </summary>
    public static MenuCommand Find(IReadOnlyList<MenuEntry> menu, IReadOnlyList<string> path)
    {
        var level = menu;
        for (var i = 0; i < path.Count; i++)
        {
            var text = path[i];
            var entry = level.FirstOrDefault(item => item switch
            {
                MenuCommand command => command.Text == text,
                SubMenu sub => sub.Text == text,
                _ => false
            }) ?? throw new EngineException(RpcErrorCodes.NotFound,
                $"No menu entry '{text}'; there are: {string.Join(", ", level.Select(TextOf).OfType<string>())}.");

            switch (entry)
            {
                case SubMenu sub when i < path.Count - 1:
                    level = sub.Items;
                    break;
                case MenuCommand command when i == path.Count - 1:
                    return command.IsEnabled
                        ? command
                        : throw new EngineException(RpcErrorCodes.NotActionable, $"'{text}' is greyed out.");
                default:
                    throw new EngineException(RpcErrorCodes.NotActionable,
                        $"'{text}' is {(entry is SubMenu ? "a submenu" : "a command")}, not what the path expects.");
            }
        }

        throw EngineException.BadParams("The menu path is empty.");
    }

    private static Dictionary<string, object?> Entry(MenuEntry entry)
    {
        return entry switch
        {
            MenuCommand command => new Dictionary<string, object?>
            {
                ["type"] = "command", ["text"] = command.Text, ["checked"] = command.IsChecked,
                ["enabled"] = command.IsEnabled, ["default"] = command.IsDefault
            },
            SubMenu sub => new Dictionary<string, object?>
                { ["type"] = "submenu", ["text"] = sub.Text, ["items"] = Of(sub.Items) },
            _ => new Dictionary<string, object?> { ["type"] = "separator" }
        };
    }

    private static string? TextOf(MenuEntry entry)
    {
        return entry switch
        {
            MenuCommand command => command.Text,
            SubMenu sub => sub.Text,
            _ => null
        };
    }
}
