using AgentsTray.Core.Config;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Presentation;

/// <summary>A page of the settings window, in the order of its navigation.</summary>
public enum SettingsPageId
{
    General,
    Agents,
    Folders,
    Terminal,
    Shortcuts,
}

/// <summary>The keys of what a search can mark: a section, or one agent or shortcut row.</summary>
public static class SettingsKeys
{
    public const string Language = "language";
    public const string DataFolder = "dataFolder";
    public const string Subscriptions = "subscriptions";
    public const string DefaultFolder = "defaultFolder";
    public const string Terminal = "terminal";
    public const string Shortcuts = "shortcuts";

    public static string Agent(string id) => "agent:" + id;

    public static string Shortcut(HotkeyAction action) => "shortcut:" + Hotkeys.Code(action);
}

/// <summary>Something a search finds: a page's title (<see cref="Key"/> null) or a marked section or row.</summary>
public sealed record SettingsEntry(SettingsPageId Page, string? Key, string Text);

/// <summary>The pages with a hit (in navigation order) and the keys to mark; an empty query marks nothing.</summary>
public sealed record SettingsMatch(IReadOnlyList<SettingsPageId> Pages, IReadOnlySet<string> Keys);

/// <summary>
/// The settings search, like an IDE's: every term of the query must appear in one entry's text (its
/// label, help, options and keywords in both languages, so either language finds it whatever the
/// interface shows), case and ё/е aside. A page with a hit stays in the navigation; its hits are marked.
/// </summary>
public static class SettingsSearch
{
    // Keywords in both languages: a setting is found by the words people use for it, in either language.
    private const string GeneralWords = "general common общие основные";
    private const string LanguageWords = "English Русский language interface язык интерфейс";
    private const string DataFolderWords = "data folder logs config settings files папка данных логи конфиг настройки файлы";
    private const string AgentWords =
        "default agent subscriptions account token name rename add remove sign in claude codex antigravity " +
        "агент подписки аккаунт токен название имя переименовать добавить удалить войти по умолчанию";
    private const string FolderWords = "default folder directory last used recent pin pinned always папка каталог последняя недавняя закрепить всегда";
    private const string TerminalWords = "terminal wt window tab console терминал окно вкладка консоль";
    private const string ShortcutWords = "keyboard shortcuts hotkeys keys keybindings keymap горячие клавиши сочетания клавиатура";

    public static IReadOnlyList<SettingsPageId> PagesFor(bool windowsTerminal, bool shortcuts) =>
    [
        SettingsPageId.General,
        SettingsPageId.Agents,
        SettingsPageId.Folders,
        .. windowsTerminal ? [SettingsPageId.Terminal] : Array.Empty<SettingsPageId>(),
        .. shortcuts ? [SettingsPageId.Shortcuts] : Array.Empty<SettingsPageId>(),
    ];

    public static string Title(Texts t, SettingsPageId page) => page switch
    {
        SettingsPageId.General => t.SettingsGeneral,
        SettingsPageId.Agents => t.SettingsAgents,
        SettingsPageId.Folders => t.SettingsFolders,
        SettingsPageId.Terminal => t.SettingsTerminal,
        _ => t.HotkeysTitle,
    };

    /// <summary>Everything the pages show, with the agents (id, name) and shortcuts of the moment.</summary>
    public static IReadOnlyList<SettingsEntry> Index(Texts t, IReadOnlyList<SettingsPageId> pages,
        IReadOnlyList<(string Id, string Name)> agents, Hotkeys hotkeys) =>
        pages.SelectMany(page => Entries(t, page, agents, hotkeys)).ToList();

    public static SettingsMatch Match(IReadOnlyList<SettingsPageId> pages, IReadOnlyList<SettingsEntry> index, string query)
    {
        var terms = Fold(query).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
        {
            return new SettingsMatch(pages, new HashSet<string>());
        }

        var hits = index.Where(entry => terms.All(Fold(entry.Text).Contains)).ToList();
        var hitPages = hits.Select(entry => entry.Page).ToHashSet();
        return new SettingsMatch(
            pages.Where(hitPages.Contains).ToList(),
            hits.Select(entry => entry.Key).OfType<string>().ToHashSet());
    }

    /// <summary>Lower case, ё as е: how both sides of a search compare.</summary>
    public static string Fold(string text) => text.ToLowerInvariant().Replace('ё', 'е');

    private static IEnumerable<SettingsEntry> Entries(Texts t, SettingsPageId page, IReadOnlyList<(string Id, string Name)> agents, Hotkeys hotkeys)
    {
        yield return new SettingsEntry(page, null, Title(t, page) + (page == SettingsPageId.General ? " " + GeneralWords : ""));
        switch (page)
        {
            case SettingsPageId.General:
                yield return new SettingsEntry(page, SettingsKeys.Language, $"{t.LanguageMenu} {LanguageWords}");
                yield return new SettingsEntry(page, SettingsKeys.DataFolder, $"{t.DataFolder} {t.DataFolderHelp} {t.OpenButton} {DataFolderWords}");
                break;
            case SettingsPageId.Agents:
                yield return new SettingsEntry(page, SettingsKeys.Subscriptions,
                    $"{t.Subscriptions} {t.SubscriptionsHelp} {t.AddClaudeSubscription} {t.RenameAccount} {t.RemoveAccount} {AgentWords}");
                foreach (var (id, name) in agents)
                {
                    yield return new SettingsEntry(page, SettingsKeys.Agent(id), name);
                }

                break;
            case SettingsPageId.Folders:
                yield return new SettingsEntry(page, SettingsKeys.DefaultFolder,
                    $"{t.DefaultFolderMenu} {t.LastUsedFolder} {t.AlwaysFolder} {t.ChooseFolder} {FolderWords}");
                break;
            case SettingsPageId.Terminal:
                yield return new SettingsEntry(page, SettingsKeys.Terminal,
                    $"{t.WindowsTerminal} {t.TerminalHelp} {t.TerminalNewWindow} {t.TerminalNewTab} {TerminalWords}");
                break;
            case SettingsPageId.Shortcuts:
                yield return new SettingsEntry(page, SettingsKeys.Shortcuts, $"{t.HotkeysTitle} {t.HotkeysHelp} {ShortcutWords}");
                foreach (var action in Hotkeys.Actions)
                {
                    yield return new SettingsEntry(page, SettingsKeys.Shortcut(action), $"{t.HotkeyActionName(action)} {hotkeys.For(action)?.Text}");
                }

                break;
        }
    }
}
