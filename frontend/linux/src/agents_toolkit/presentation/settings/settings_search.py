"""The settings search, like an IDE's (UI/Components/Settings/Helpers/SettingsSearch.cs).

Every term of the query must appear in one entry's text (its label, help, options and search words, in every language
the app speaks, so either language finds it whatever the interface shows), case and ё/е aside. A page with a hit stays
in the tree with its sections; its hits are marked.
"""

from __future__ import annotations

from collections.abc import Callable, Iterator, Sequence

from agents_toolkit.domain import hotkeys as hotkey_rules
from agents_toolkit.domain.config import ALL_LANGUAGES
from agents_toolkit.domain.text import lower_invariant, trim
from agents_toolkit.presentation.settings import settings_keys as keys
from agents_toolkit.presentation.settings import settings_tree
from agents_toolkit.presentation.settings.models import SettingsEntry, SettingsMatch, SettingsNode
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.texts import Texts, texts_for
from agents_toolkit.protocol.models import HotkeyAction, Hotkeys


def title(t: Texts, page: SettingsPageId) -> str:
    match page:
        case SettingsPageId.APPEARANCE:
            return t.settings_appearance
        case SettingsPageId.LANGUAGE:
            return t.language_menu
        case SettingsPageId.TILES:
            return t.settings_tiles
        case SettingsPageId.SYSTEM:
            return t.settings_system
        case SettingsPageId.AGENTS:
            return t.settings_agents
        case SettingsPageId.SUBSCRIPTIONS:
            return t.subscriptions
        case SettingsPageId.VERSIONS:
            return t.settings_versions
        case SettingsPageId.CONFIGURATIONS:
            return t.settings_configurations
        case SettingsPageId.TELEMETRY:
            return t.settings_telemetry
        case SettingsPageId.MEMORY:
            return t.settings_memory
        case SettingsPageId.TOOLKIT:
            return t.settings_toolkit
        case SettingsPageId.MCP:
            return t.settings_mcp
        case SettingsPageId.MACHINES:
            return t.settings_machines
        case SettingsPageId.LAUNCH:
            return t.settings_launch
        case SettingsPageId.METHOD:
            return t.settings_method
        case SettingsPageId.FOLDERS:
            return t.settings_folders
        case SettingsPageId.TERMINAL | SettingsPageId.TERMINAL_APP:
            return t.settings_terminal
        case SettingsPageId.HISTORY:
            return t.settings_history
        case _:
            return t.hotkeys_title


def index(
    nodes: Sequence[SettingsNode], agents: Sequence[tuple[str, str]], hotkeys: Hotkeys
) -> tuple[SettingsEntry, ...]:
    """Everything the tree shows, with the agents (id, name) and shortcuts of the moment."""
    return tuple(entry for node in nodes for entry in _entries(node.page, agents, hotkeys))


def match(nodes: Sequence[SettingsNode], entries: Sequence[SettingsEntry], query: str) -> SettingsMatch:
    every = tuple(node.page for node in nodes)
    terms = _terms(fold(query))
    if not terms:
        return SettingsMatch(pages=every, hits=every, keys=frozenset())
    hits = [entry for entry in entries if all(term in fold(entry.text) for term in terms)]
    hit_pages = {entry.page for entry in hits}
    # A section that matched brings its pages; every hit brings the sections above it.
    found = {
        page
        for page in every
        if page in hit_pages or any(above in hit_pages for above in settings_tree.ancestors(nodes, page))
    }
    kept = found | {above for page in found for above in settings_tree.ancestors(nodes, page)}
    return SettingsMatch(
        pages=tuple(page for page in every if page in kept),
        hits=tuple(page for page in every if page in found),
        keys=frozenset(entry.key for entry in hits if entry.key is not None),
    )


def fold(text: str) -> str:
    """Lower case, ё as е: how both sides of a search compare."""
    return lower_invariant(text).replace("ё", "е")


def _terms(text: str) -> list[str]:
    """The query's words, split at white space as .NET counts it (String.Split with no separators)."""
    words: list[str] = []
    word: list[str] = []
    for char in text:
        if trim(char) == "":
            if word:
                words.append("".join(word))
                word = []
        else:
            word.append(char)
    if word:
        words.append("".join(word))
    return words


def _entries(page: SettingsPageId, agents: Sequence[tuple[str, str]], hotkeys: Hotkeys) -> Iterator[SettingsEntry]:
    yield SettingsEntry(
        page=page, key=None, text=_in_every_language(lambda t: f"{title(t, page)} {_title_words(t, page)}")
    )
    match page:
        case SettingsPageId.LANGUAGE:
            yield _entry(
                page, keys.LANGUAGE, lambda t: f"{t.language_menu} {t.language_name} {t.search_words_language}"
            )
        case SettingsPageId.TILES:
            yield _entry(
                page,
                keys.TILE_VIEW,
                lambda t: (
                    f"{t.tile_view_title} {t.view_auto} {t.view_auto_detail} {t.view_tiles} {t.view_icons} "
                    f"{t.view_list} {t.search_words_tile_view}"
                ),
            )
            yield _entry(
                page,
                keys.TILES,
                lambda t: (
                    f"{t.tiles_title} {t.tiles_help} {t.column_shown} {t.column_background} {t.show_all_tiles} "
                    f"{t.search_words_tiles}"
                ),
            )
            for account_id, name in agents:
                yield SettingsEntry(page=page, key=keys.tile(account_id), text=name)
        case SettingsPageId.SYSTEM:
            yield _entry(
                page,
                keys.DATA_FOLDER,
                lambda t: f"{t.data_folder} {t.data_folder_help} {t.open_button} {t.search_words_data_folder}",
            )
        case SettingsPageId.SUBSCRIPTIONS:
            yield _entry(
                page,
                keys.SUBSCRIPTIONS,
                lambda t: (
                    f"{t.subscriptions} {t.subscriptions_help} {t.add_claude_subscription} {t.rename_account} "
                    f"{t.remove_account} {t.search_words_agents}"
                ),
            )
            for account_id, name in agents:
                yield SettingsEntry(page=page, key=keys.agent(account_id), text=name)
        case SettingsPageId.VERSIONS:
            yield _entry(
                page,
                keys.INSTALLS,
                lambda t: (
                    f"{t.installs_field} {t.installs_help} {t.version_title} {t.switch_field} {t.column_method} "
                    f"{t.install_title} {t.install_field} {t.uninstall_button} {t.search_words_versions}"
                ),
            )
            yield _entry(page, keys.FREEZE, lambda t: f"{t.updates_title} {t.freeze_updates}")
        case SettingsPageId.CONFIGURATIONS:
            yield _entry(
                page,
                keys.CONFIGURATIONS,
                lambda t: (
                    f"{t.configurations_field} {t.configurations_help} {t.arguments_field} "
                    f"{t.environment_field} {t.add_flag} {t.search_words_configurations}"
                ),
            )
        case SettingsPageId.TELEMETRY:
            yield _entry(page, keys.TELEMETRY, lambda t: f"{t.telemetry_field} {t.search_words_telemetry}")
        case SettingsPageId.MEMORY:
            yield _entry(
                page,
                keys.MEMORY,
                lambda t: (
                    f"{t.memory_help} {t.memory_enable} {t.memory_state_field} {t.memory_data_field} "
                    f"{t.memory_import_title} {t.memory_import_find} {t.memory_import_run} {t.search_words_memory}"
                ),
            )
        case SettingsPageId.TOOLKIT:
            yield _entry(
                page,
                keys.TOOLKIT,
                lambda t: (
                    f"{t.toolkit_help} {t.toolkit_enable} {t.toolkit_subscriptions_field} "
                    f"{t.toolkit_conflicts_title} {t.search_words_toolkit}"
                ),
            )
        case SettingsPageId.MCP:
            yield _entry(
                page,
                keys.MCP,
                lambda t: (
                    f"{t.tokens_field} {t.agents_open_sessions} {t.agents_send_prompts} {t.agents_run_headless} "
                    f"{t.search_words_mcp}"
                ),
            )
        case SettingsPageId.MACHINES:
            yield _entry(
                page,
                keys.MACHINES,
                lambda t: (
                    f"{t.machines_field} {t.machines_help} {t.add_machine} {t.clean_machine} {t.update_machine} "
                    f"{t.machine_folders_field} {t.search_words_machines}"
                ),
            )
        case SettingsPageId.METHOD:
            yield _entry(
                page,
                keys.METHODS,
                lambda t: (
                    f"{t.method_scope_field} {t.method_scope_all} {t.methods_field} {t.method_help} "
                    f"{t.install_plugin} {t.method_subscriptions_help} {t.stop_action_field} {t.search_words_method}"
                ),
            )
        case SettingsPageId.FOLDERS:
            yield _entry(
                page,
                keys.DEFAULT_FOLDER,
                lambda t: (
                    f"{t.default_folder_menu} {t.last_used_folder} {t.always_folder} {t.choose_folder} "
                    f"{t.search_words_folders}"
                ),
            )
        case SettingsPageId.TERMINAL:
            yield _entry(
                page,
                keys.TERMINAL,
                lambda t: (
                    f"{t.windows_terminal} {t.terminal_help} {t.terminal_new_window} {t.terminal_new_tab} "
                    f"{t.search_words_terminal}"
                ),
            )
        case SettingsPageId.TERMINAL_APP:
            yield _entry(
                page,
                keys.TERMINAL_APP,
                lambda t: f"{t.terminal_app_field} {t.terminal_app_help} {t.search_words_terminal_app}",
            )
        case SettingsPageId.HISTORY:
            yield _entry(
                page,
                keys.HISTORY_FOLDERS,
                lambda t: (
                    f"{t.history_folders_title} {t.history_folders_help} {t.column_pinned} {t.column_shown} "
                    f"{t.add_history_folder} {t.search_words_history}"
                ),
            )
        case SettingsPageId.SHORTCUTS:
            yield _entry(
                page, keys.SHORTCUTS, lambda t: f"{t.hotkeys_title} {t.hotkeys_help} {t.search_words_shortcuts}"
            )
            for action in hotkey_rules.ACTIONS:
                hotkey = hotkey_rules.hotkey_for(hotkeys, action)
                names = _action_names(action)
                shown = hotkey_rules.text(hotkey) if hotkey is not None else ""
                yield SettingsEntry(page=page, key=keys.shortcut(action), text=f"{names} {shown}")
        case _:
            pass


def _entry(page: SettingsPageId, key: str, text: Callable[[Texts], str]) -> SettingsEntry:
    return SettingsEntry(page=page, key=key, text=_in_every_language(text))


def _title_words(t: Texts, page: SettingsPageId) -> str:
    """Words that find a whole section or page by its title."""
    match page:
        case SettingsPageId.APPEARANCE:
            return t.search_words_appearance
        case SettingsPageId.SYSTEM:
            return t.search_words_system
        case SettingsPageId.LAUNCH:
            return t.search_words_launch
        case _:
            return ""


def _action_names(action: HotkeyAction) -> str:
    return _in_every_language(lambda t: t.hotkey_action_name(action))


def _in_every_language(text: Callable[[Texts], str]) -> str:
    return " ".join(text(texts_for(language)) for language in ALL_LANGUAGES)
