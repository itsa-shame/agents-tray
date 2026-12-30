"""The settings search (UI.Tests/Components/Settings/SettingsSearchTests.cs)."""

from __future__ import annotations

from agents_toolkit.domain import hotkeys
from agents_toolkit.presentation.settings import settings_keys as keys
from agents_toolkit.presentation.settings import settings_search, settings_tree
from agents_toolkit.presentation.settings.models import SettingsMatch
from agents_toolkit.presentation.settings.page_ids import SettingsPageId, TerminalSetting
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import HotkeyAction, Language

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
AGENTS = (("main", "Claude · Main"), ("codex", "Codex"))
KEYS = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, hotkeys.parse("Win+Alt+A"))
TREE = settings_tree.nodes_for(TerminalSetting.WINDOWS_TERMINAL, True)
ALL_PAGES = tuple(node.page for node in TREE)


def find(query: str) -> SettingsMatch:
    return settings_search.match(TREE, settings_search.index(TREE, AGENTS, KEYS), query)


def test_an_empty_query_shows_every_page_and_marks_nothing() -> None:
    match = find("  ")

    assert match.pages == ALL_PAGES
    assert match.hits == ALL_PAGES
    assert match.keys == frozenset()


def test_a_hit_keeps_its_sections_above_it_in_the_tree() -> None:
    match = find("english")

    assert match.pages == (SettingsPageId.APPEARANCE, SettingsPageId.LANGUAGE)
    assert match.hits == (SettingsPageId.LANGUAGE,)
    assert keys.LANGUAGE in match.keys


def test_installing_an_agent_is_found_on_cli_control_in_either_language() -> None:
    assert SettingsPageId.VERSIONS in find("install with").hits
    assert SettingsPageId.VERSIONS in find("установить через").hits


def test_linux_finds_the_emulator_page_and_not_windows_terminal() -> None:
    linux = settings_tree.nodes_for(TerminalSetting.EMULATOR, False)
    index = settings_search.index(linux, AGENTS, KEYS)

    kitty = settings_search.match(linux, index, "kitty")
    # The Method page lists the terminals found, kitty among them.
    assert kitty.hits == (SettingsPageId.METHOD, SettingsPageId.TERMINAL_APP)
    assert keys.TERMINAL_APP in kitty.keys
    assert SettingsPageId.TERMINAL_APP in settings_search.match(linux, index, "эмулятор").hits
    assert settings_search.match(linux, index, "windows terminal").hits == ()


def test_a_section_title_finds_the_whole_section() -> None:
    match = find("launch")

    assert match.pages == (
        SettingsPageId.LAUNCH,
        SettingsPageId.METHOD,
        SettingsPageId.FOLDERS,
        SettingsPageId.TERMINAL,
    )
    assert match.hits == match.pages


def test_a_setting_is_found_by_its_label_options_and_keywords() -> None:
    assert find("new tab").pages == (SettingsPageId.LAUNCH, SettingsPageId.TERMINAL)
    assert find("new tab").hits == (SettingsPageId.TERMINAL,)
    assert keys.TERMINAL in find("new tab").keys
    assert find("logs").hits == (SettingsPageId.SYSTEM,)
    assert keys.DATA_FOLDER in find("logs").keys
    assert keys.DEFAULT_FOLDER in find("PIN").keys


def test_tiles_are_found_by_hiding_colours_and_views_in_either_language() -> None:
    for query in ("hide", "background", "icons", "скрыть", "цвет"):
        match = find(query)
        assert SettingsPageId.TILES in match.hits
        assert keys.TILES in match.keys or keys.TILE_VIEW in match.keys, query

    assert keys.tile("codex") in find("codex").keys
    assert find("by number").pages == (SettingsPageId.APPEARANCE, SettingsPageId.TILES)


def test_project_folders_of_the_history_are_found_by_pinning_and_hiding_in_either_language() -> None:
    for query in ("project folders", "pinned tab", "папки проектов", "закрепить"):
        match = find(query)
        assert SettingsPageId.HISTORY in match.hits
        assert keys.HISTORY_FOLDERS in match.keys


def test_agents_and_shortcuts_are_found_by_name_and_keys() -> None:
    codex = find("codex")
    assert keys.agent("codex") in codex.keys
    assert keys.agent("main") not in codex.keys

    shortcut = find("win+alt+a")
    assert shortcut.pages == (SettingsPageId.SHORTCUTS,)
    assert keys.shortcut(HotkeyAction.TOGGLE_CARD) in shortcut.keys


def test_subscriptions_are_found_by_what_can_be_done_with_them() -> None:
    assert find("rename").pages == (SettingsPageId.AGENTS, SettingsPageId.SUBSCRIPTIONS)
    assert keys.SUBSCRIPTIONS in find("master").keys
    assert keys.SUBSCRIPTIONS in find("переименовать").keys


def test_every_language_finds_a_setting_by_its_labels_and_words() -> None:
    assert keys.SHORTCUTS in find("горячие").keys
    assert keys.SHORTCUTS in find("hotkeys").keys
    assert keys.DATA_FOLDER in find("папка данных").keys
    assert keys.shortcut(HotkeyAction.HISTORY) in find("история").keys
    assert keys.TERMINAL in find("вкладка").keys
    assert keys.LANGUAGE in find("русский").keys


def test_every_term_must_match_in_any_case() -> None:
    assert find("terminal logs").pages == ()
    assert keys.DEFAULT_FOLDER in find("ПОСЛЕДНЯЯ папка").keys
    assert keys.LANGUAGE in find("язык").keys
    assert keys.SHORTCUTS in find("сочетания клавиш").keys


def test_yo_and_ye_are_the_same_letter() -> None:
    assert settings_search.fold("ЕЩЁ") == "еще"


def test_a_page_title_finds_the_whole_page() -> None:
    match = find("folders")

    # The history's project folders say "folders" too, and so do a server's folders on the Machines page.
    assert match.pages == (
        SettingsPageId.MACHINES,
        SettingsPageId.LAUNCH,
        SettingsPageId.FOLDERS,
        SettingsPageId.HISTORY,
    )
    assert match.hits == (SettingsPageId.MACHINES, SettingsPageId.FOLDERS, SettingsPageId.HISTORY)


def test_nothing_found_gives_no_pages() -> None:
    match = find("xyzzy")

    assert match.pages == ()
    assert match.hits == ()


def test_each_page_has_a_title() -> None:
    assert settings_search.title(EN, SettingsPageId.SHORTCUTS) == "Keyboard shortcuts"
    assert settings_search.title(EN, SettingsPageId.APPEARANCE) == "Appearance & Behavior"
    assert settings_search.title(RU, SettingsPageId.APPEARANCE) == "Внешний вид и поведение"
    assert settings_search.title(RU, SettingsPageId.LANGUAGE) == "Язык"
    assert all(settings_search.title(EN, page) for page in ALL_PAGES)


def test_server_words_find_the_machines_page_in_either_language() -> None:
    assert find("ssh").hits == (SettingsPageId.MACHINES,)
    # The shared toolkit's texts name MCP servers ("MCP-серверы") too.
    assert find("сервер").hits == (SettingsPageId.TOOLKIT, SettingsPageId.MCP, SettingsPageId.MACHINES)
    assert SettingsPageId.MACHINES in find("машины").hits


def test_toolkit_words_find_the_shared_toolkit_page_in_either_language() -> None:
    assert SettingsPageId.TOOLKIT in find("skills").hits
    assert SettingsPageId.TOOLKIT in find("mcp servers").hits
    assert SettingsPageId.TOOLKIT in find("подключённые подписки").hits


def test_mcp_finds_the_trays_own_server_and_not_the_launch_method() -> None:
    assert SettingsPageId.MCP in find("mcp").hits
    assert SettingsPageId.MCP in find("MCP-сервер").hits
    assert SettingsPageId.MCP in find("без терминала").hits
    assert SettingsPageId.METHOD not in find("mcp").hits
